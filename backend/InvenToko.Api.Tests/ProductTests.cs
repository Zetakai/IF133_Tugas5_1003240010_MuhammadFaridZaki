using System.Net;
using System.Net.Http.Json;
using InvenToko.Api.Dtos;
using static InvenToko.Api.Tests.TestHelpers;

namespace InvenToko.Api.Tests;

// test use case utama: CRUD produk dari sisi API
public class ProductTests : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client;

    public ProductTests(ApiFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetAll_tanpa_login_dapat_data_contoh()
    {
        var products = await _client.GetFromJsonAsync<List<ProductDto>>("/api/products");

        Assert.NotNull(products);
        Assert.Contains(products, p => p.Name == "Keyboard Mechanical");
    }

    [Fact]
    public async Task Search_nama_produk_tidak_peduli_huruf_besar_kecil()
    {
        var products = await _client.GetFromJsonAsync<List<ProductDto>>("/api/products?search=MOUSE");

        Assert.NotNull(products);
        Assert.Single(products);
        Assert.Equal("Mouse Wireless", products[0].Name);
    }

    [Fact]
    public async Task Create_tanpa_token_401()
    {
        var response = await _client.PostAsJsonAsync("/api/products",
            new { name = "Produk Gelap", price = 1000, stock = 1 });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Create_data_tidak_valid_400_dengan_error_per_field()
    {
        var token = await LoginAdminAsync(_client);

        // nama isinya spasi, harga minus, stok ga dikirim
        var response = await _client.SendAsync(WithToken(HttpMethod.Post, "/api/products", token,
            new { name = "   ", price = -5 }));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("\"Name\"", body);
        Assert.Contains("\"Price\"", body);
        Assert.Contains("Stock wajib diisi.", body);
    }

    [Fact]
    public async Task Create_kategori_tidak_ada_400()
    {
        var token = await LoginAdminAsync(_client);

        var response = await _client.SendAsync(WithToken(HttpMethod.Post, "/api/products", token,
            new { name = "Produk Nyasar", price = 1000, stock = 1, categoryId = 999 }));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("CategoryId", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Crud_lengkap_create_read_update_delete()
    {
        var token = await LoginAdminAsync(_client);

        // CREATE
        var create = await _client.SendAsync(WithToken(HttpMethod.Post, "/api/products", token,
            new { name = "Flashdisk 64GB", description = "USB 3.2", price = 85000, stock = 20, categoryId = 3 }));
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        var created = await create.Content.ReadFromJsonAsync<ProductDto>();
        Assert.Equal("Aksesoris Komputer", created!.CategoryName);
        Assert.Equal("admin", created.UpdatedBy);
        Assert.NotNull(create.Headers.Location);

        // READ
        var read = await _client.GetFromJsonAsync<ProductDto>($"/api/products/{created.Id}");
        Assert.Equal("Flashdisk 64GB", read!.Name);

        // UPDATE
        var update = await _client.SendAsync(WithToken(HttpMethod.Put, $"/api/products/{created.Id}", token,
            new { name = "Flashdisk 128GB", description = "USB 3.2", price = 120000, stock = 15, categoryId = 3 }));
        Assert.Equal(HttpStatusCode.NoContent, update.StatusCode);

        var afterUpdate = await _client.GetFromJsonAsync<ProductDto>($"/api/products/{created.Id}");
        Assert.Equal("Flashdisk 128GB", afterUpdate!.Name);
        Assert.Equal(120000m, afterUpdate.Price);
        Assert.Equal(15, afterUpdate.Stock);

        // DELETE
        var delete = await _client.SendAsync(WithToken(HttpMethod.Delete, $"/api/products/{created.Id}", token));
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);

        var afterDelete = await _client.GetAsync($"/api/products/{created.Id}");
        Assert.Equal(HttpStatusCode.NotFound, afterDelete.StatusCode);
    }

    [Fact]
    public async Task User_biasa_boleh_tambah_produk_tapi_tidak_boleh_hapus()
    {
        var token = await RegisterAndLoginUserAsync(_client);

        var create = await _client.SendAsync(WithToken(HttpMethod.Post, "/api/products", token,
            new { name = "Penghapus", price = 2000, stock = 40, categoryId = 2 }));
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        var created = await create.Content.ReadFromJsonAsync<ProductDto>();

        var delete = await _client.SendAsync(WithToken(HttpMethod.Delete, $"/api/products/{created!.Id}", token));
        Assert.Equal(HttpStatusCode.Forbidden, delete.StatusCode);

        // produknya masih ada
        var stillThere = await _client.GetAsync($"/api/products/{created.Id}");
        Assert.Equal(HttpStatusCode.OK, stillThere.StatusCode);
    }

    [Fact]
    public async Task Update_produk_yang_tidak_ada_404()
    {
        var token = await LoginAdminAsync(_client);

        var response = await _client.SendAsync(WithToken(HttpMethod.Put, "/api/products/99999", token,
            new { name = "Tidak Ada", price = 1, stock = 1 }));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Json_rusak_400_dengan_pesan_jelas()
    {
        var token = await LoginAdminAsync(_client);
        var request = WithToken(HttpMethod.Post, "/api/products", token);
        request.Content = new StringContent("{\"name\": \"Rusak\",", System.Text.Encoding.UTF8, "application/json");

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("Format JSON tidak valid", await response.Content.ReadAsStringAsync());
    }
}
