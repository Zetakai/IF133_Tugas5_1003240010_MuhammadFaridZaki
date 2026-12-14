using InvenToko.Api.Dtos;
using InvenToko.Api.Entities;
using InvenToko.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvenToko.Api.Controllers;

// daftar user, cuma Admin yang boleh lihat
// PasswordHash ga ikut karena yang dikirim UserDto, bukan entity User
[ApiController]
[Route("api/users")]
[Produces("application/json")]
[Authorize(Roles = Roles.Admin)]
public class UsersController : ControllerBase
{
    private readonly AuthService _service;

    public UsersController(AuthService service)
    {
        _service = service;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<UserDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IEnumerable<UserDto>>> GetAll()
    {
        return Ok(await _service.GetAllAsync());
    }
}
