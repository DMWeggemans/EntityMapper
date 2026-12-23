using EntityMapper.APISample.Application.Interfaces;
using EntityMapper.APISample.Application.DTOs;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;

namespace EntityMapper.APISample.Controllers;

[ApiController]
[Route("{controller}")]
public sealed class UsersController(IUserService userService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
        => Ok(await userService.GetAllAsync(cancellationToken));

    [HttpGet("NoMap")]
    public async Task<IActionResult> GetAllWithoutMap(CancellationToken cancellationToken)
        => Ok(await userService.GetAllWithoutMapAsync(cancellationToken));

    [HttpGet("Email")]
    public async Task<IActionResult> GetByEmail([FromQuery, Required] string email, CancellationToken cancellationToken)
    {
        UserLoginDTO? user = await userService.GetByEmailAsync(email, cancellationToken);
        if (user is null)
            return NotFound(new { Error = "User not found!" });

        return Ok(user);
    }
}
