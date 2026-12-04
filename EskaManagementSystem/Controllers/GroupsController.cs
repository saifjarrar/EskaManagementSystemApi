using EskaManagementSystem.Entities.DTOs.Group;
using EskaManagementSystem.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EskaManagementSystem.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = "ESKAOnly")]
public class GroupsController : ControllerBase
{
    private readonly IGroupService _groupService;

    public GroupsController(IGroupService groupService)
    {
        _groupService = groupService;
    }

    [HttpPost]
    public async Task<IActionResult> CreateGroup(
        CreateGroupRequestDto request)
    {
        try
        {
            var group = await _groupService.CreateGroupAsync(request);

            return CreatedAtAction(
                nameof(GetGroupById),
                new { id = group.Id },
                group);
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

    [HttpGet]
    public async Task<IActionResult> GetGroups(
        [FromQuery] string? search,
        [FromQuery] int? companyId)
    {
        var groups = await _groupService.GetGroupsAsync(
            search,
            companyId);

        return Ok(groups);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetGroupById(int id)
    {
        var group = await _groupService.GetGroupByIdAsync(id);

        if (group is null)
        {
            return NotFound(new { message = "Group not found." });
        }

        return Ok(group);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateGroup(
        int id,
        UpdateGroupRequestDto request)
    {
        try
        {
            var group = await _groupService.UpdateGroupAsync(id, request);

            if (group is null)
            {
                return NotFound(new { message = "Group not found." });
            }

            return Ok(group);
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

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteGroup(int id)
    {
        var deleted = await _groupService.DeleteGroupAsync(id);

        if (!deleted)
        {
            var group = await _groupService.GetGroupByIdAsync(id);

            if (group is null)
            {
                return NotFound(new { message = "Group not found." });
            }

            return Conflict(new
            {
                message = "Cannot delete this group because users are assigned to it."
            });
        }

        return Ok(new { message = "Group deleted successfully." });
    }
}
