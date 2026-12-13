using System.Security.Claims;
using EskaManagementSystem.Entities.DTOs.UserGroup;
using EskaManagementSystem.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EskaManagementSystem.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class UserGroupsController : ControllerBase
{
    private readonly IUserGroupService _userGroupService;

    public UserGroupsController(IUserGroupService userGroupService)
    {
        _userGroupService = userGroupService;
    }

    private bool IsEska => User.IsInRole("ESKA");

    private bool IsAdmin => User.IsInRole("Admin");

    private int? GetAllowedCompanyId()
    {
        if (IsEska)
        {
            return null;
        }

        var companyIdClaim =
            User.FindFirst("companyId")?.Value ??
            User.FindFirst("CompanyId")?.Value;

        return int.TryParse(companyIdClaim, out var companyId)
            ? companyId
            : null;
    }

    private bool HasPermission()
    {
        return IsEska || (IsAdmin && GetAllowedCompanyId().HasValue);
    }

    [HttpGet("me")]
    public async Task<IActionResult> GetMyGroups()
    {
        var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(userIdValue, out var userId))
            return Unauthorized(new { message = "Invalid user identity." });

        var result = await _userGroupService.GetUserGroupsAsync(userId);
        if (result is null)
            return NotFound(new { message = "User not found." });

        return Ok(result);
    }

    [HttpGet("{userId:int}")]
    public async Task<IActionResult> GetUserGroups(int userId)
    {
        if (!HasPermission())
        {
            return Forbid();
        }

        var result = await _userGroupService.GetUserGroupsAsync(
            userId,
            GetAllowedCompanyId());

        if (result is null)
        {
            return NotFound(new { message = "User not found." });
        }

        return Ok(result);
    }

    [HttpPut("{userId:int}")]
    public async Task<IActionResult> AssignUserGroups(
        int userId,
        AssignUserGroupsRequestDto request)
    {
        if (!HasPermission())
        {
            return Forbid();
        }

        try
        {
            var result = await _userGroupService.AssignUserGroupsAsync(
                userId,
                request,
                GetAllowedCompanyId());

            if (result is null)
            {
                return NotFound(new { message = "User not found." });
            }

            return Ok(result);
        }
        catch (KeyNotFoundException exception)
        {
            return NotFound(new { message = exception.Message });
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(new { message = exception.Message });
        }
    }
}
