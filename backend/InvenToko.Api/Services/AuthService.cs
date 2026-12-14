using InvenToko.Api.Data;
using InvenToko.Api.Dtos;
using InvenToko.Api.Entities;
using InvenToko.Api.Errors;
using InvenToko.Api.Mappings;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace InvenToko.Api.Services;

// urusan register, login, dan data user
public class AuthService
{
    private readonly AppDbContext _db;
    private readonly TokenService _tokenService;
    private readonly IPasswordHasher<User> _passwordHasher;
    private readonly ILogger<AuthService> _logger;

    public AuthService(AppDbContext db, TokenService tokenService, IPasswordHasher<User> passwordHasher, ILogger<AuthService> logger)
    {
        _db = db;
        _tokenService = tokenService;
        _passwordHasher = passwordHasher;
        _logger = logger;
    }

    public async Task<UserDto> RegisterAsync(RegisterDto dto)
    {
        var username = dto.Username!.Trim();

        if (await _db.Users.AnyAsync(u => u.Username == username))
        {
            throw new ConflictException("Username sudah dipakai.", $"Username '{username}' sudah terdaftar, pakai username lain.");
        }

        // user baru selalu role User, Admin cuma dibikin dari seeder
        var user = new User { Username = username, Role = Roles.User };
        user.PasswordHash = _passwordHasher.HashPassword(user, dto.Password!);

        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        _logger.LogInformation("User baru terdaftar: {Username} (id {UserId})", user.Username, user.Id);
        return user.ToDto();
    }

    public async Task<TokenDto> LoginAsync(LoginDto dto)
    {
        var username = dto.Username!.Trim();
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Username == username);

        // pesan error dibikin sama persis buat "user ga ada" dan "password salah"
        // biar orang ga bisa nebak username mana yang terdaftar
        if (user is null)
        {
            _logger.LogWarning("Login gagal: username {Username} tidak terdaftar", username);
            throw new UnauthorizedException("Username atau password salah.");
        }

        var result = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, dto.Password!);
        if (result == PasswordVerificationResult.Failed)
        {
            _logger.LogWarning("Login gagal: password salah untuk {Username}", username);
            throw new UnauthorizedException("Username atau password salah.");
        }

        if (result == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash = _passwordHasher.HashPassword(user, dto.Password!);
            await _db.SaveChangesAsync();
        }

        // yang dicatat cuma username + role, token-nya jangan
        _logger.LogInformation("Login berhasil: {Username} ({Role})", user.Username, user.Role);
        return _tokenService.CreateToken(user);
    }

    public async Task<UserDto> GetByIdAsync(int id)
    {
        var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == id)
            ?? throw new NotFoundException("User", id);

        return user.ToDto();
    }

    public async Task<List<UserDto>> GetAllAsync()
    {
        var users = await _db.Users.AsNoTracking().OrderBy(u => u.Id).ToListAsync();
        return users.Select(u => u.ToDto()).ToList();
    }
}
