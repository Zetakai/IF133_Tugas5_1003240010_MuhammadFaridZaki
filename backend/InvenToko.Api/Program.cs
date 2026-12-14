using System.Diagnostics;
using System.Text;
using InvenToko.Api.Data;
using InvenToko.Api.Entities;
using InvenToko.Api.Errors;
using InvenToko.Api.Middleware;
using InvenToko.Api.Options;
using InvenToko.Api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

// ===== Logging =====
// log ke console satu baris per kejadian, ada jamnya
builder.Logging.AddSimpleConsole(options =>
{
    options.SingleLine = true;
    options.TimestampFormat = "HH:mm:ss ";
});

// ===== Database =====
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

// ===== Format error =====
// semua error dibalikin dalam bentuk ProblemDetails (JSON) yang sama
// ditambah traceId biar gampang dicocokin sama log server
builder.Services.AddProblemDetails(options =>
{
    options.CustomizeProblemDetails = ctx =>
    {
        ctx.ProblemDetails.Instance ??= ctx.HttpContext.Request.Path;
        ctx.ProblemDetails.Extensions["traceId"] = Activity.Current?.Id ?? ctx.HttpContext.TraceIdentifier;

        // 404/405 dari routing (endpoint-nya emang ga ada) dikasih penjelasan juga
        ctx.ProblemDetails.Detail ??= ctx.ProblemDetails.Status switch
        {
            StatusCodes.Status404NotFound => "Alamat endpoint tidak ditemukan.",
            StatusCodes.Status405MethodNotAllowed => "HTTP method ini tidak didukung untuk endpoint tersebut.",
            _ => null
        };
    };
});
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

// ===== Controller + response kalau validasi DTO gagal =====
builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        options.InvalidModelStateResponseFactory = context =>
        {
            var http = context.HttpContext;
            var logger = http.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("Validation");

            // yang dicatat cuma nama field yang salah, isinya jangan (bisa aja itu password)
            var fields = context.ModelState.Where(x => x.Value?.Errors.Count > 0).Select(x => x.Key);
            logger.LogWarning("Validasi gagal di {Method} {Path}, field: {Fields}", http.Request.Method, http.Request.Path, string.Join(", ", fields));

            var factory = http.RequestServices.GetRequiredService<ProblemDetailsFactory>();
            var problem = factory.CreateValidationProblemDetails(http, context.ModelState,
                StatusCodes.Status400BadRequest, "Data yang dikirim tidak valid.");

            // error dari JSON parser (key-nya diawali "$") isinya teknis banget, diganti pesan yang gampang dibaca
            // "dto" = parameter body-nya null, otomatis muncul kalau JSON rusak / body kosong
            problem.Errors.Remove("dto");
            foreach (var key in problem.Errors.Keys.Where(k => k.StartsWith('$')).ToList())
            {
                problem.Errors.Remove(key);
                if (key == "$")
                {
                    problem.Errors["body"] = ["Format JSON tidak valid. Cek tanda kutip, koma, dan kurung."];
                }
                else
                {
                    // "$.price" -> "Price"
                    var field = key[2..];
                    problem.Errors[char.ToUpper(field[0]) + field[1..]] = ["Tipe data tidak sesuai."];
                }
            }
            if (problem.Errors.Count == 0)
            {
                problem.Errors["body"] = ["Body request wajib diisi dalam format JSON."];
            }

            return new BadRequestObjectResult(problem) { ContentTypes = { "application/problem+json" } };
        };
    });

// ===== Service (logika bisnis) =====
builder.Services.AddScoped<ProductService>();
builder.Services.AddScoped<CategoryService>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<TokenService>();
builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();

// ===== JWT =====
// Jwt:Key ga ada di appsettings.json, wajib diisi lewat user-secrets (development)
// atau environment variable Jwt__Key (production)
builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection(JwtOptions.SectionName));
var jwt = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();

// waktu `dotnet ef` jalan ga perlu cek key, biar migration tetap bisa dibuat
if (!EF.IsDesignTime && (string.IsNullOrWhiteSpace(jwt.Key) || Encoding.UTF8.GetByteCount(jwt.Key) < 32))
{
    throw new InvalidOperationException(
        "Jwt:Key belum diset atau kurang dari 32 karakter. " +
        "Set dulu: dotnet user-secrets set \"Jwt:Key\" \"<kunci-acak-minimal-32-karakter>\" --project backend/InvenToko.Api");
}

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        // pakai nama claim apa adanya ("role", "unique_name", "sub")
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = jwt.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key ?? string.Empty)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1),
            NameClaimType = "unique_name",
            RoleClaimType = "role"
        };

        // bawaan-nya 401/403 balikin body kosong, di sini diganti ProblemDetails biar seragam
        options.Events = new JwtBearerEvents
        {
            OnAuthenticationFailed = ctx =>
            {
                var logger = ctx.HttpContext.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("Auth");
                // yang dicatat cuma jenis error-nya, token-nya jangan
                logger.LogWarning("Token ditolak: {Reason}", ctx.Exception.GetType().Name);
                return Task.CompletedTask;
            },
            OnChallenge = async ctx =>
            {
                ctx.HandleResponse();
                var detail = ctx.AuthenticateFailure switch
                {
                    SecurityTokenExpiredException => "Token sudah kedaluwarsa, silakan login lagi.",
                    not null => "Token tidak valid.",
                    null => "Endpoint ini butuh login. Kirim header Authorization: Bearer <token>."
                };
                ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
                ctx.Response.Headers.WWWAuthenticate = "Bearer";
                await ctx.HttpContext.RequestServices.GetRequiredService<IProblemDetailsService>().WriteAsync(new ProblemDetailsContext
                {
                    HttpContext = ctx.HttpContext,
                    ProblemDetails = { Status = StatusCodes.Status401Unauthorized, Title = "Belum login.", Detail = detail }
                });
            },
            OnForbidden = async ctx =>
            {
                ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
                await ctx.HttpContext.RequestServices.GetRequiredService<IProblemDetailsService>().WriteAsync(new ProblemDetailsContext
                {
                    HttpContext = ctx.HttpContext,
                    ProblemDetails =
                    {
                        Status = StatusCodes.Status403Forbidden,
                        Title = "Akses ditolak.",
                        Detail = "Role kamu tidak punya izin untuk aksi ini."
                    }
                });
            }
        };
    });
builder.Services.AddAuthorization();

// ===== CORS =====
// origin yang boleh diambil dari config: di Development cuma localhost frontend,
// di Production kosong (berarti ga ada origin lain yang diizinkan)
const string CorsPolicy = "Frontend";
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options =>
{
    options.AddPolicy(CorsPolicy, policy =>
    {
        if (allowedOrigins.Length > 0)
        {
            policy.WithOrigins(allowedOrigins)
                .WithMethods("GET", "POST", "PUT", "DELETE")
                .WithHeaders("Content-Type", "Authorization");
        }
    });
});

// ===== Swagger =====
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "InvenToko API - Inventaris Toko",
        Version = "v1",
        Description = "Backend aplikasi InvenToko (IF133 Tugas 5). Login dulu di /api/auth/login lalu klik Authorize."
    });

    // tombol "Authorize" di swagger buat masukin token
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Tempel accessToken dari /api/auth/login (tanpa kata Bearer)."
    });
    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = []
    });
});

var app = builder.Build();

app.Logger.LogInformation("Environment: {Environment}", app.Environment.EnvironmentName);
app.Logger.LogInformation("CORS origin yang diizinkan: {Origins}",
    allowedOrigins.Length > 0 ? string.Join(", ", allowedOrigins) : "(tidak ada)");

// migration + akun admin pertama
await DbInitializer.InitializeAsync(app.Services);

// urutan middleware penting:
// logging paling luar biar status akhirnya (termasuk 500) ikut kecatat
app.UseMiddleware<RequestLoggingMiddleware>();
app.UseExceptionHandler();
// response error yang body-nya kosong (misal 404 route ga ada) diubah jadi ProblemDetails
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "InvenToko API v1");
        // biar swagger langsung kebuka di http://localhost:5116/
        options.RoutePrefix = string.Empty;
    });
}
else
{
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseCors(CorsPolicy);
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

// biar project test bisa nyalain aplikasi ini lewat WebApplicationFactory<Program>
public partial class Program;
