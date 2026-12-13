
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

    [HttpPut("me")]
    [Authorize]
    public async Task<IActionResult> UpdateMyProfile(
        UpdateMyProfileRequestDto request)
    {
        var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!int.TryParse(userIdValue, out var userId))
        {
            return Unauthorized(new { message = "Invalid user identity." });
        }

        try
        {
            var user = await _userService.UpdateMyProfileAsync(userId, request);

            if (user is null)
            {
                return NotFound(new { message = "User not found." });
            }

            return Ok(user);
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(new { message = exception.Message });
        }
    }

    [HttpPost]
    [Authorize(Policy = "ESKAOrAdmin")]
    public async Task<IActionResult> CreateUser(CreateUserRequestDto request)
    {
        int? allowedCompanyId = null;

        if (User.IsInRole("Admin"))
        {
            if (!TryGetAdminCompanyId(out var companyId))
                return Unauthorized();

            if (request.IsAdmin || !request.SystemUser)
                return Forbid();

            allowedCompanyId = companyId;
        }

        try
        {
            var user = await _userService.CreateUserAsync(
                request,
                allowedCompanyId);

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
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }

    [HttpGet]
    [Authorize(Policy = "ESKAOrAdmin")]
    public async Task<IActionResult> GetUsers(
        [FromQuery] string? search,
        [FromQuery] int? companyId)
    {
        int? allowedCompanyId = null;

        if (User.IsInRole("Admin"))
        {
            if (!TryGetAdminCompanyId(out var adminCompanyId))
                return Unauthorized();

            allowedCompanyId = adminCompanyId;
        }

        var users = await _userService.GetUsersAsync(
            search,
            companyId,
            allowedCompanyId);

        return Ok(users);
    }

    [HttpGet("{id:int}")]
    [Authorize(Policy = "ESKAOrAdmin")]
    public async Task<IActionResult> GetUserById(int id)
    {
        int? allowedCompanyId = null;

        if (User.IsInRole("Admin"))
        {
            if (!TryGetAdminCompanyId(out var companyId))
                return Unauthorized();

            allowedCompanyId = companyId;
        }

        var user = await _userService.GetUserByIdAsync(
            id,
            allowedCompanyId);

        if (user is null)
            return NotFound(new { message = "User not found." });

        return Ok(user);
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = "ESKAOrAdmin")]
    public async Task<IActionResult> UpdateUser(
        int id,
        UpdateUserRequestDto request)
    {
        int? allowedCompanyId = null;

        if (User.IsInRole("Admin"))
        {
            if (!TryGetAdminCompanyId(out var companyId))
                return Unauthorized();

            if (request.IsAdmin || !request.SystemUser)
                return Forbid();

            allowedCompanyId = companyId;
        }

        try
        {
            var user = await _userService.UpdateUserAsync(
                id,
                request,
                allowedCompanyId);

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
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = "ESKAOrAdmin")]
    public async Task<IActionResult> DeleteUser(int id)
    {
        int? allowedCompanyId = null;

        if (User.IsInRole("Admin"))
        {
            if (!TryGetAdminCompanyId(out var companyId))
                return Unauthorized();

            allowedCompanyId = companyId;
        }

        var deleted = await _userService.DeleteUserAsync(
            id,
            allowedCompanyId);

        if (!deleted)
            return NotFound(new { message = "User not found." });

        return Ok(new { message = "User deleted successfully." });
    }

    private bool TryGetAdminCompanyId(out int companyId)
    {
        var companyIdValue = User.FindFirstValue("companyId") ??
            User.FindFirstValue("CompanyId");

        return int.TryParse(companyIdValue, out companyId);
    }
}
