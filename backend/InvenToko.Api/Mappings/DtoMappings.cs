using InvenToko.Api.Dtos;
using InvenToko.Api.Entities;

namespace InvenToko.Api.Mappings;

// ngubah entity jadi DTO, ditaruh di satu tempat biar ga diulang-ulang
public static class DtoMappings
{
    public static ProductDto ToDto(this Product p) =>
        new(p.Id, p.Name, p.Description, p.Price, p.Stock, p.CategoryId, p.Category?.Name,
            DateTime.SpecifyKind(p.UpdatedAt, DateTimeKind.Utc), p.UpdatedBy);

    // sqlite ga nyimpen info zona waktu, jadi ditandain lagi kalau ini UTC
    public static UserDto ToDto(this User u) =>
        new(u.Id, u.Username, u.Role, DateTime.SpecifyKind(u.CreatedAt, DateTimeKind.Utc));
}
