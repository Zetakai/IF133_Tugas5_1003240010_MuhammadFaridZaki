namespace InvenToko.Api.Options;

// isi dari bagian "Jwt" di appsettings.json
// Key sengaja ga ditulis di appsettings, diisi lewat user-secrets / environment variable
public class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = string.Empty;

    public string Audience { get; set; } = string.Empty;

    public string? Key { get; set; }

    public int ExpiresMinutes { get; set; } = 60;
}
