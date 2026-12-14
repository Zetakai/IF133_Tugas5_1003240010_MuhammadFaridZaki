namespace InvenToko.Api.Entities;

// tabel user buat login
public class User
{
    public int Id { get; set; }

    public string Username { get; set; } = string.Empty;

    // yang disimpan cuma hash-nya, password asli ga pernah disimpan
    // field ini ga boleh ikut keluar di response
    public string PasswordHash { get; set; } = string.Empty;

    public string Role { get; set; } = Roles.User;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
