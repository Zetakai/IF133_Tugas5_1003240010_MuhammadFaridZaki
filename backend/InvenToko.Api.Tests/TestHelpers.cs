using System.Net.Http.Headers;
using System.Net.Http.Json;
using InvenToko.Api.Dtos;

namespace InvenToko.Api.Tests;

// fungsi bantu biar isi test lebih pendek
public static class TestHelpers
{
    public static async Task<string> LoginAsync(HttpClient client, string username, string password)
    {
        var response = await client.PostAsJsonAsync("/api/auth/login", new { username, password });
        response.EnsureSuccessStatusCode();

        var token = await response.Content.ReadFromJsonAsync<TokenDto>();
        return token!.AccessToken;
    }

    public static Task<string> LoginAdminAsync(HttpClient client) =>
        LoginAsync(client, ApiFactory.AdminUsername, ApiFactory.AdminPassword);

    // daftar user baru (role User) dengan nama acak, lalu login
    public static async Task<string> RegisterAndLoginUserAsync(HttpClient client)
    {
        var username = "user_" + Guid.NewGuid().ToString("N")[..8];
        const string password = "Rahasia123";

        var response = await client.PostAsJsonAsync("/api/auth/register", new { username, password });
        response.EnsureSuccessStatusCode();

        return await LoginAsync(client, username, password);
    }

    // bikin request dengan header Authorization: Bearer <token>
    public static HttpRequestMessage WithToken(HttpMethod method, string url, string token, object? body = null)
    {
        var request = new HttpRequestMessage(method, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }
        return request;
    }
}
