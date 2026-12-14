using System.ComponentModel.DataAnnotations;
using InvenToko.Api.Validation;

namespace InvenToko.Api.Dtos;

// body POST /api/categories
public class CreateCategoryDto
{
    [Required(ErrorMessage = "Name wajib diisi.")]
    [NotBlank]
    [StringLength(50, MinimumLength = 3, ErrorMessage = "Name harus 3-50 karakter.")]
    public string? Name { get; set; }
}

// body PUT /api/categories/{id}
public class UpdateCategoryDto
{
    [Required(ErrorMessage = "Name wajib diisi.")]
    [NotBlank]
    [StringLength(50, MinimumLength = 3, ErrorMessage = "Name harus 3-50 karakter.")]
    public string? Name { get; set; }
}

// yang dikirim balik ke client, plus jumlah produknya
public record CategoryDto(int Id, string Name, int ProductCount);
