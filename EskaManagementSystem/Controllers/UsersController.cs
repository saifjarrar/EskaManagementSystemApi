
using System.Security.Claims;
using EskaManagementSystem.Entities.DTOs.User;
using EskaManagementSystem.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EskaManagementSystem.Controllers;

[ApiController]
[Route("api/[controller]")]
public class UsersController : ControllerBase
{
    private readonly IUserService _userService;

    public UsersController(IUserService userService)
    {
        _userService = userService;
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<IActionResult> GetMyProfile()
    {
        var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!int.TryParse(userIdValue, out var userId))
            return Unauthorized(new { message = "Invalid user identity." });

        var user = await _userService.GetUserByIdAsync(userId);

        if (user is null)
            return NotFound(new { message = "User not found." });

        return Ok(user);
    }

    [HttpPost]
    [Authorize(Policy = "ESKAOrAdmin")]
    public async Task<IActionResult> CreateUser(CreateUserRequestDto request)
    {
        if (User.IsInRole("Admin"))
        {
            if (!TryGetAdminCompanyId(out var companyId))
                return Unauthorized();

            if (request.IsAdmin || !request.SystemUser)
                return Forbid();

            // Admin can only create users in their own company.
            request.CompanyId = companyId;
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
    [Authorize(Policy = "ESKAOrAdmin")]
    public async Task<IActionResult> GetUsers(
        [FromQuery] string? search,
        [FromQuery] int? companyId)
    {
        if (User.IsInRole("Admin"))
        {
            if (!TryGetAdminCompanyId(out var adminCompanyId))
                return Unauthorized();

            // Ignore any companyId sent by the client.
            companyId = adminCompanyId;
        }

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
    [Authorize(Policy = "ESKAOrAdmin")]
    public async Task<IActionResult> GetUserById(int id)
    {
        var user = await _userService.GetUserByIdAsync(id);

        if (user is null)
            return NotFound(new { message = "User not found." });

        if (User.IsInRole("Admin"))
        {
            if (!TryGetAdminCompanyId(out var companyId))
                return Unauthorized();

            if (user.CompanyId != companyId ||
                user.IsAdmin ||
                !user.SystemUser)
            {
                return NotFound(new { message = "User not found." });
            }
        }

        return Ok(user);
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = "ESKAOrAdmin")]
    public async Task<IActionResult> UpdateUser(
        int id,
        UpdateUserRequestDto request)
    {
        if (User.IsInRole("Admin"))
        {
            if (!TryGetAdminCompanyId(out var companyId))
                return Unauthorized();

            if (request.IsAdmin || !request.SystemUser)
                return Forbid();

            var existingUser = await _userService.GetUserByIdAsync(id);

            if (existingUser is null ||
                existingUser.CompanyId != companyId ||
                existingUser.IsAdmin ||
                !existingUser.SystemUser)
            {
                return NotFound(new { message = "User not found." });
            }

            // Prevent moving the user to another company.
            request.CompanyId = companyId;
        }

        try
        {
            var user = await _userService.UpdateUserAsync(id, request);

            if (user is null)
                return NotFound(new { message = "User not found." });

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
    [Authorize(Policy = "ESKAOrAdmin")]
    public async Task<IActionResult> DeleteUser(int id)
    {
        if (User.IsInRole("Admin"))
        {
            if (!TryGetAdminCompanyId(out var companyId))
                return Unauthorized();

            var existingUser = await _userService.GetUserByIdAsync(id);

            if (existingUser is null ||
                existingUser.CompanyId != companyId ||
                existingUser.IsAdmin ||
                !existingUser.SystemUser)
            {
                return NotFound(new { message = "User not found." });
            }
        }

        var deleted = await _userService.DeleteUserAsync(id);

        if (!deleted)
            return NotFound(new { message = "User not found." });

        return Ok(new { message = "User deleted successfully." });
    }

    private bool TryGetAdminCompanyId(out int companyId)
    {
        var companyIdValue = User.FindFirstValue("companyId");

        return int.TryParse(companyIdValue, out companyId);
    }
}
