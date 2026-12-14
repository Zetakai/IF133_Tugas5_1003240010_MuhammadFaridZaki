using InvenToko.Api.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace InvenToko.Api.Data;

// dijalanin sekali waktu aplikasi start:
// 1. terapkan migration (kalau Database:MigrateOnStartup = true, default-nya cuma di Development)
// 2. bikin akun Admin pertama dari konfigurasi (password-nya dari user-secrets / env var, ga ditulis di kode)
public static class DbInitializer
{
    public static async Task InitializeAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var config = scope.ServiceProvider.GetRequiredService<IConfiguration>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("DbInitializer");

        if (config.GetValue<bool>("Database:MigrateOnStartup"))
        {
            await db.Database.MigrateAsync();
        }
        else if ((await db.Database.GetPendingMigrationsAsync()).Any())
        {
            logger.LogError("Masih ada migration yang belum diterapkan. Jalankan: dotnet ef database update --project backend/InvenToko.Api");
            return;
        }

        var username = config["SeedAdmin:Username"] ?? "admin";
        var password = config["SeedAdmin:Password"];

        if (string.IsNullOrWhiteSpace(password) || password.Length < 8)
        {
            logger.LogWarning("SeedAdmin:Password belum diset (minimal 8 karakter), akun admin tidak dibuat.");
            return;
        }

        if (await db.Users.AnyAsync(u => u.Username == username))
        {
            return;
        }

        var admin = new User { Username = username, Role = Roles.Admin };
        admin.PasswordHash = hasher.HashPassword(admin, password);
        db.Users.Add(admin);
        await db.SaveChangesAsync();

        logger.LogInformation("Akun admin '{Username}' dibuat.", username);
    }
}
