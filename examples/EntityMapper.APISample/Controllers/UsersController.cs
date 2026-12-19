using System.ComponentModel.DataAnnotations;
using EntityMapper.APISample.Application.DTOs;
using EntityMapper.APISample.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace EntityMapper.APISample.Controllers;

[ApiController]
[Route("api/users")]
public sealed class UsersController(IUserService userService) : ControllerBase
{
    /// <summary>Gets all users with their refresh-token expiration dates.</summary>
    [HttpGet]
    [ProducesResponseType<List<UserLoginDto>>(StatusCodes.Status200OK)]
    public Task<List<UserLoginDto>> GetAll(CancellationToken cancellationToken)
        => userService.GetAllAsync(cancellationToken);

    /// <summary>Gets one user by email with their refresh-token expiration dates.</summary>
    [HttpGet("by-email")]
    [ProducesResponseType<UserLoginDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserLoginDto>> GetByEmail(
        [FromQuery, Required] string email,
        CancellationToken cancellationToken)
    {
        UserLoginDto? user = await userService.GetByEmailAsync(email, cancellationToken);
        return user is null ? NotFound() : Ok(user);
    }
}
