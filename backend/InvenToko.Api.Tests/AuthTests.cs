using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using InvenToko.Api.Dtos;
using static InvenToko.Api.Tests.TestHelpers;

namespace InvenToko.Api.Tests;

// test login, register, dan endpoint yang butuh token
public class AuthTests : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client;

    public AuthTests(ApiFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Login_admin_benar_dapat_token()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/login",
            new { username = ApiFactory.AdminUsername, password = ApiFactory.AdminPassword });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var token = await response.Content.ReadFromJsonAsync<TokenDto>();
        Assert.False(string.IsNullOrEmpty(token!.AccessToken));
        Assert.Equal("Admin", token.Role);
        Assert.Equal("Bearer", token.TokenType);
    }

    [Fact]
    public async Task Login_password_salah_ditolak_401()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/login",
            new { username = ApiFactory.AdminUsername, password = "salah12345" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("Username atau password salah.", body);
    }

    [Fact]
    public async Task Register_password_lemah_ditolak_400()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/register",
            new { username = "budi_lemah", password = "12345678" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("Password harus ada huruf dan angka.", body);
    }

    [Fact]
    public async Task Register_username_sudah_dipakai_409()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/register",
            new { username = ApiFactory.AdminUsername, password = "Rahasia123" });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Me_tanpa_token_401()
    {
        var response = await _client.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Me_pakai_token_200_dan_passwordHash_tidak_ikut()
    {
        var token = await LoginAdminAsync(_client);

        var response = await _client.SendAsync(WithToken(HttpMethod.Get, "/api/auth/me", token));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;
        Assert.Equal("admin", json.GetProperty("username").GetString());
        Assert.False(json.TryGetProperty("passwordHash", out _));
    }

    [Fact]
    public async Task Token_dipalsukan_ditolak_401()
    {
        var token = await LoginAdminAsync(_client);
        // ubah 1 huruf di bagian tanda tangan
        var palsu = token[..^2] + (token[^2] == 'A' ? 'B' : 'A') + token[^1];

        var response = await _client.SendAsync(WithToken(HttpMethod.Get, "/api/auth/me", palsu));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Daftar_user_pakai_role_User_ditolak_403()
    {
        var token = await RegisterAndLoginUserAsync(_client);

        var response = await _client.SendAsync(WithToken(HttpMethod.Get, "/api/users", token));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Daftar_user_pakai_role_Admin_200()
    {
        var token = await LoginAdminAsync(_client);

        var response = await _client.SendAsync(WithToken(HttpMethod.Get, "/api/users", token));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var users = await response.Content.ReadFromJsonAsync<List<UserDto>>();
        Assert.Contains(users!, u => u.Role == "Admin");
    }
}
