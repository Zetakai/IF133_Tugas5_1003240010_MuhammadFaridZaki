using System.ComponentModel.DataAnnotations;

namespace InvenToko.Api.Validation;

// [Required] masih nerima "   " (isinya spasi doang), jadi dibikin attribute sendiri
[AttributeUsage(AttributeTargets.Property)]
public class NotBlankAttribute : ValidationAttribute
{
    public NotBlankAttribute() : base("{0} tidak boleh kosong atau isinya spasi saja.")
    {
    }

    public override bool IsValid(object? value) =>
        value is null || (value is string s && !string.IsNullOrWhiteSpace(s));
}
