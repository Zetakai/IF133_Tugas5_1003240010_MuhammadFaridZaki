using System.Net;
using System.Net.Http.Json;
using InvenToko.Api.Dtos;
using static InvenToko.Api.Tests.TestHelpers;

namespace InvenToko.Api.Tests;

// test kategori dan aturan CORS
public class CategoryAndCorsTests : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client;

    public CategoryAndCorsTests(ApiFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Create_kategori_nama_dobel_409()
    {
        var token = await LoginAdminAsync(_client);

        var response = await _client.SendAsync(WithToken(HttpMethod.Post, "/api/categories", token,
            new { name = "Elektronik" }));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Hapus_kategori_produknya_tetap_ada_tanpa_kategori()
    {
        var token = await LoginAdminAsync(_client);

        var category = await (await _client.SendAsync(WithToken(HttpMethod.Post, "/api/categories", token,
            new { name = "Kategori Sementara" }))).Content.ReadFromJsonAsync<CategoryDto>();
        var product = await (await _client.SendAsync(WithToken(HttpMethod.Post, "/api/products", token,
            new { name = "Barang Sementara", price = 500, stock = 1, categoryId = category!.Id }))).Content.ReadFromJsonAsync<ProductDto>();

        var delete = await _client.SendAsync(WithToken(HttpMethod.Delete, $"/api/categories/{category.Id}", token));
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);

        var after = await _client.GetFromJsonAsync<ProductDto>($"/api/products/{product!.Id}");
        Assert.Null(after!.CategoryId);
    }

    [Fact]
    public async Task Cors_origin_frontend_diizinkan()
    {
        var request = new HttpRequestMessage(HttpMethod.Options, "/api/products");
        request.Headers.Add("Origin", "http://localhost:4200");
        request.Headers.Add("Access-Control-Request-Method", "POST");
        request.Headers.Add("Access-Control-Request-Headers", "authorization,content-type");

        var response = await _client.SendAsync(request);

        Assert.True(response.Headers.TryGetValues("Access-Control-Allow-Origin", out var origins));
        Assert.Equal("http://localhost:4200", origins.Single());
    }

    [Fact]
    public async Task Cors_origin_asing_tidak_dapat_header()
    {
        var request = new HttpRequestMessage(HttpMethod.Options, "/api/products");
        request.Headers.Add("Origin", "https://situs-asing.example");
        request.Headers.Add("Access-Control-Request-Method", "POST");

        var response = await _client.SendAsync(request);

        Assert.False(response.Headers.Contains("Access-Control-Allow-Origin"));
    }
}
