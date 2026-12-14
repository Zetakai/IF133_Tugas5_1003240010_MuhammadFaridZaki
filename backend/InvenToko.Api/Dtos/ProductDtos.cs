using System.ComponentModel.DataAnnotations;
using InvenToko.Api.Validation;

namespace InvenToko.Api.Dtos;

// body POST /api/products
// ga ada Id, Id-nya dibikin database
public class CreateProductDto
{
    [Required(ErrorMessage = "Name wajib diisi.")]
    [NotBlank]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Name harus 3-100 karakter.")]
    public string? Name { get; set; }

    [StringLength(250, ErrorMessage = "Description maksimal 250 karakter.")]
    public string? Description { get; set; }

    // pakai decimal? + Required biar kalau field-nya lupa dikirim ketahuan (bukan diem-diem jadi 0)
    [Required(ErrorMessage = "Price wajib diisi.")]
    [Range(0, 999_999_999, ErrorMessage = "Price harus antara 0 sampai 999.999.999.")]
    public decimal? Price { get; set; }

    [Required(ErrorMessage = "Stock wajib diisi.")]
    [Range(0, 1_000_000, ErrorMessage = "Stock harus antara 0 sampai 1.000.000.")]
    public int? Stock { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "CategoryId harus bilangan positif.")]
    public int? CategoryId { get; set; }
}

// body PUT /api/products/{id}
// dipisah dari Create biar nanti aturannya bisa beda tanpa saling ganggu
public class UpdateProductDto
{
    [Required(ErrorMessage = "Name wajib diisi.")]
    [NotBlank]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Name harus 3-100 karakter.")]
    public string? Name { get; set; }

    [StringLength(250, ErrorMessage = "Description maksimal 250 karakter.")]
    public string? Description { get; set; }

    [Required(ErrorMessage = "Price wajib diisi.")]
    [Range(0, 999_999_999, ErrorMessage = "Price harus antara 0 sampai 999.999.999.")]
    public decimal? Price { get; set; }

    [Required(ErrorMessage = "Stock wajib diisi.")]
    [Range(0, 1_000_000, ErrorMessage = "Stock harus antara 0 sampai 1.000.000.")]
    public int? Stock { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "CategoryId harus bilangan positif.")]
    public int? CategoryId { get; set; }
}

// yang dikirim balik ke client
public record ProductDto(
    int Id,
    string Name,
    string? Description,
    decimal Price,
    int Stock,
    int? CategoryId,
    string? CategoryName,
    DateTime UpdatedAt,
    string? UpdatedBy);
