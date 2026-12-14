using System.Text;
using InvenToko.Api.Dtos;
using InvenToko.Api.Entities;
using InvenToko.Api.Options;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace InvenToko.Api.Services;

// bikin token JWT setelah login berhasil
public class TokenService
{
    private readonly JwtOptions _options;

    public TokenService(IOptions<JwtOptions> options)
    {
        _options = options.Value;
    }

    public TokenDto CreateToken(User user)
    {
        var expiresAt = DateTime.UtcNow.AddMinutes(_options.ExpiresMinutes);

        // isi token: id user, username, role
        // jangan taruh data rahasia di sini, isi JWT bisa dibaca siapa aja (cuma ga bisa diubah)
        var claims = new Dictionary<string, object>
        {
            [JwtRegisteredClaimNames.Sub] = user.Id.ToString(),
            [JwtRegisteredClaimNames.UniqueName] = user.Username,
            ["role"] = user.Role,
            [JwtRegisteredClaimNames.Jti] = Guid.NewGuid().ToString()
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.Key!));

        var descriptor = new SecurityTokenDescriptor
        {
            Claims = claims,
            Issuer = _options.Issuer,
            Audience = _options.Audience,
            Expires = expiresAt,
            SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256)
        };

        var token = new JsonWebTokenHandler().CreateToken(descriptor);

        return new TokenDto(token, "Bearer", expiresAt, user.Username, user.Role);
    }
}
