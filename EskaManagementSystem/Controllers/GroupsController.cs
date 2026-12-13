
using System.Security.Claims;
using EskaManagementSystem.Entities.DTOs.Group;
using EskaManagementSystem.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EskaManagementSystem.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class GroupsController : ControllerBase
{
    private readonly IGroupService _groupService;

    public GroupsController(IGroupService groupService)
    {
        _groupService = groupService;
    }

    private bool IsEska =>
        User.IsInRole("ESKA");

    private bool IsAdmin =>
        User.IsInRole("Admin");

    private int? GetAllowedCompanyId()
    {
        if (IsEska)
            return null;

        var companyIdClaim =
            User.FindFirst("companyId")?.Value ??
            User.FindFirst("CompanyId")?.Value;

        if (int.TryParse(companyIdClaim, out var companyId))
            return companyId;

        return null;
    }

    private bool HasPermission()
    {
        return IsEska || (IsAdmin && GetAllowedCompanyId().HasValue);
    }

    [HttpPost]
    public async Task<IActionResult> CreateGroup(
        CreateGroupRequestDto request)
    {
        if (!HasPermission())
            return Forbid();

        try
        {
            var group = await _groupService.CreateGroupAsync(
                request,
                GetAllowedCompanyId());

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
        if (!HasPermission())
            return Forbid();

        var groups = await _groupService.GetGroupsAsync(
            search,
            companyId,
            GetAllowedCompanyId());

        return Ok(groups);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetGroupById(int id)
    {
        if (!HasPermission())
            return Forbid();

        var group = await _groupService.GetGroupByIdAsync(
            id,
            GetAllowedCompanyId());

        if (group is null)
        {
            return NotFound(new { message = "Group not found." });
        }

        return Ok(group);
    }

    [HttpGet("{id:int}/members")]
    public async Task<IActionResult> GetGroupMembers(int id)
    {
        if (!HasPermission())
            return Forbid();

        var companyId = GetAllowedCompanyId();
        var group = await _groupService.GetGroupByIdAsync(id, companyId);

        if (group is null)
            return NotFound(new { message = "Group not found." });

        var members = await _groupService.GetGroupMembersAsync(id, companyId);
        return Ok(members);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateGroup(
        int id,
        UpdateGroupRequestDto request)
    {
        if (!HasPermission())
            return Forbid();

        try
        {
            var group = await _groupService.UpdateGroupAsync(
                id,
                request,
                GetAllowedCompanyId());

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
        if (!HasPermission())
            return Forbid();

        var companyId = GetAllowedCompanyId();

        var deleted = await _groupService.DeleteGroupAsync(
            id,
            companyId);

        if (!deleted)
        {
            var group = await _groupService.GetGroupByIdAsync(
                id,
                companyId);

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
