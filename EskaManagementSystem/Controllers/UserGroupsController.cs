using EskaManagementSystem.Entities.DTOs.UserGroup;
using EskaManagementSystem.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EskaManagementSystem.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = "ESKAOnly")]
public class UserGroupsController : ControllerBase
{
    private readonly IUserGroupService _userGroupService;

    public UserGroupsController(IUserGroupService userGroupService)
    {
        _userGroupService = userGroupService;
    }

    [HttpGet("{userId:int}")]
    public async Task<IActionResult> GetUserGroups(int userId)
    {
        var result = await _userGroupService.GetUserGroupsAsync(userId);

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
        try
        {
            var result = await _userGroupService.AssignUserGroupsAsync(
                userId,
                request);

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
