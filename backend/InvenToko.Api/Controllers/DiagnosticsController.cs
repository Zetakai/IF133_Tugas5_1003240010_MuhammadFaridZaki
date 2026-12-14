using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvenToko.Api.Controllers;

// endpoint buat ngetes error 500 (unexpected error)
// cuma aktif di Development, di Production balikin 404
[ApiController]
[Route("api/diagnostics")]
[Produces("application/json")]
[AllowAnonymous]
public class DiagnosticsController : ControllerBase
{
    private readonly IWebHostEnvironment _env;

    public DiagnosticsController(IWebHostEnvironment env)
    {
        _env = env;
    }

    [HttpGet("error")]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public IActionResult ThrowError()
    {
        if (!_env.IsDevelopment())
        {
            return NotFound();
        }

        // pura-puranya ada error yang ga ketebak, pesan ini harusnya cuma muncul di log server
        throw new InvalidOperationException("Simulasi error: koneksi ke database putus (connection string rahasia).");
    }
}
