using EskaManagementSystem.Entities.DTOs.User;
using EskaManagementSystem.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EskaManagementSystem.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = "ESKAOrAdmin")]
public class UsersController : ControllerBase
{
    private readonly IUserService _userService;

    public UsersController(IUserService userService)
    {
        _userService = userService;
    }

    [HttpPost]
    public async Task<IActionResult> CreateUser(
        CreateUserRequestDto request)
    {
        if (User.IsInRole("Admin") &&
            (request.IsAdmin || !request.SystemUser))
        {
            return Forbid();
        }

        try
        {
            var user = await _userService.CreateUserAsync(request);

            return CreatedAtAction(
                nameof(GetUserById),
                new { id = user.Id },
                user);
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { message = exception.Message });
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(new { message = exception.Message });
        }
        catch (KeyNotFoundException exception)
        {
            return NotFound(new { message = exception.Message });
        }
    }

    [HttpGet]
    public async Task<IActionResult> GetUsers(
        [FromQuery] string? search,
        [FromQuery] int? companyId)
    {
        var users = await _userService.GetUsersAsync(search, companyId);

        if (User.IsInRole("Admin"))
        {
            users = users
                .Where(user => !user.IsAdmin && user.SystemUser)
                .ToList();
        }

        return Ok(users);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetUserById(int id)
    {
        var user = await _userService.GetUserByIdAsync(id);

        if (user is null ||
            (User.IsInRole("Admin") &&
             (user.IsAdmin || !user.SystemUser)))
        {
            return NotFound(new { message = "User not found." });
        }

        return Ok(user);
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = "ESKAOnly")]
    public async Task<IActionResult> UpdateUser(
        int id,
        UpdateUserRequestDto request)
    {
        try
        {
            var user = await _userService.UpdateUserAsync(id, request);

            if (user is null)
            {
                return NotFound(new { message = "User not found." });
            }

            return Ok(user);
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { message = exception.Message });
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(new { message = exception.Message });
        }
        catch (KeyNotFoundException exception)
        {
            return NotFound(new { message = exception.Message });
        }
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = "ESKAOnly")]
    public async Task<IActionResult> DeleteUser(int id)
    {
        var deleted = await _userService.DeleteUserAsync(id);

        if (!deleted)
        {
            return NotFound(new { message = "User not found." });
        }

        return Ok(new { message = "User deleted successfully." });
    }
}
