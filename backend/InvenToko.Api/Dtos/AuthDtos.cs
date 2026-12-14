using System.ComponentModel.DataAnnotations;
using InvenToko.Api.Validation;

namespace InvenToko.Api.Dtos;

// body POST /api/auth/register
// sengaja ga ada field Role, jadi orang ga bisa daftar langsung jadi Admin
public class RegisterDto
{
    [Required(ErrorMessage = "Username wajib diisi.")]
    [StringLength(30, MinimumLength = 3, ErrorMessage = "Username harus 3-30 karakter.")]
    [RegularExpression("^[a-zA-Z0-9_]+$", ErrorMessage = "Username cuma boleh huruf, angka, dan underscore.")]
    public string? Username { get; set; }

    [Required(ErrorMessage = "Password wajib diisi.")]
    [StringLength(64, MinimumLength = 8, ErrorMessage = "Password harus 8-64 karakter.")]
    [RegularExpression("^(?=.*[A-Za-z])(?=.*[0-9]).+$", ErrorMessage = "Password harus ada huruf dan angka.")]
    public string? Password { get; set; }
}

// body POST /api/auth/login
public class LoginDto
{
    [Required(ErrorMessage = "Username wajib diisi.")]
    [NotBlank]
    public string? Username { get; set; }

    [Required(ErrorMessage = "Password wajib diisi.")]
    public string? Password { get; set; }
}

// response login
public record TokenDto(string AccessToken, string TokenType, DateTime ExpiresAt, string Username, string Role);

// data user yang aman buat dikirim (tanpa PasswordHash)
public record UserDto(int Id, string Username, string Role, DateTime CreatedAt);
