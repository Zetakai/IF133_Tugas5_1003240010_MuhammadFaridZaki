namespace InvenToko.Api.Entities;

// tabel produk (studi kasus inventory toko)
// validasi input sekarang ada di DTO, entity cuma bentuk tabelnya
public class Product
{
    // primary key, otomatis dari database
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public decimal Price { get; set; }

    public int Stock { get; set; }

    // foreign key ke Category, boleh kosong (produk belum ada kategori)
    public int? CategoryId { get; set; }

    public Category? Category { get; set; }

    // kapan terakhir diubah dan oleh siapa (username), diisi otomatis sama service
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public string? UpdatedBy { get; set; }
}
