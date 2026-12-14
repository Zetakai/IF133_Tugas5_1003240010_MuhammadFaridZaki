namespace InvenToko.Api.Entities;

// tabel kategori, 1 kategori bisa punya banyak produk
public class Category
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    // list produk yang masuk kategori ini
    public List<Product> Products { get; set; } = new();
}
