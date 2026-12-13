
using EskaManagementSystem.Data;
using EskaManagementSystem.Entities.DTOs.Group;
using EskaManagementSystem.Models;
using EskaManagementSystem.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EskaManagementSystem.Services;

public class GroupService : IGroupService
{
    private readonly AppDBContext _context;

    public GroupService(AppDBContext context)
    {
        _context = context;
    }

    public async Task<GroupResponseDto> CreateGroupAsync(
        CreateGroupRequestDto request,
        int? allowedCompanyId = null)
    {
        var companyId = allowedCompanyId ?? request.CompanyId;

        if (allowedCompanyId.HasValue &&
            request.CompanyId != allowedCompanyId.Value)
        {
            request.CompanyId = allowedCompanyId.Value;
        }

        var companyExists = await _context.Companies
            .AnyAsync(company => company.Id == companyId);

        if (!companyExists)
        {
            throw new KeyNotFoundException(
                "The selected company was not found.");
        }

        var groupName = request.Name.Trim();

        if (await _context.Groups.AnyAsync(group =>
            group.CompanyId == companyId &&
            group.Name == groupName))
        {
            throw new InvalidOperationException(
                "A group with this name already exists in the selected company.");
        }

        var group = new Group
        {
            Name = groupName,
            Description = request.Description.Trim(),
            CompanyId = companyId,
            IsActive = true
        };

        _context.Groups.Add(group);
        await _context.SaveChangesAsync();

        return await GetRequiredGroupResponseAsync(group.Id);
    }

    public async Task<List<GroupResponseDto>> GetGroupsAsync(
        string? search,
        int? companyId,
        int? allowedCompanyId = null)
    {
        var effectiveCompanyId = allowedCompanyId ?? companyId;

        var query = _context.Groups
            .AsNoTracking()
            .Include(group => group.Company)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var searchTerm = search.Trim();

            query = query.Where(group =>
                group.Name.Contains(searchTerm));
        }

        if (effectiveCompanyId.HasValue)
        {
            query = query.Where(group =>
                group.CompanyId == effectiveCompanyId.Value);
        }

        var groups = await query
            .OrderBy(group => group.Name)
            .ToListAsync();

        return groups.Select(MapToResponse).ToList();
    }

    public async Task<List<GroupMemberDto>> GetGroupMembersAsync(
        int id,
        int? allowedCompanyId = null)
    {
        var groupQuery = _context.Groups
            .AsNoTracking()
            .Where(group => group.Id == id);

        if (allowedCompanyId.HasValue)
        {
            groupQuery = groupQuery.Where(group =>
                group.CompanyId == allowedCompanyId.Value);
        }

        if (!await groupQuery.AnyAsync())
        {
            return new List<GroupMemberDto>();
        }

        return await _context.UserGroups
            .AsNoTracking()
            .Where(userGroup => userGroup.GroupId == id)
            .OrderBy(userGroup => userGroup.User.Name)
            .Select(userGroup => new GroupMemberDto
            {
                UserId = userGroup.User.Id,
                UserName = userGroup.User.Name,
                Email = userGroup.User.Email,
                IsActive = userGroup.User.IsActive
            })
            .ToListAsync();
    }

    public async Task<GroupResponseDto?> GetGroupByIdAsync(
        int id,
        int? allowedCompanyId = null)
    {
        var query = _context.Groups
            .AsNoTracking()
            .Include(group => group.Company)
            .Where(group => group.Id == id);

        if (allowedCompanyId.HasValue)
        {
            query = query.Where(group =>
                group.CompanyId == allowedCompanyId.Value);
        }

        var group = await query.FirstOrDefaultAsync();

        return group is null ? null : MapToResponse(group);
    }

    public async Task<GroupResponseDto?> UpdateGroupAsync(
        int id,
        UpdateGroupRequestDto request,
        int? allowedCompanyId = null)
    {
        var groupQuery = _context.Groups
            .Where(group => group.Id == id);

        if (allowedCompanyId.HasValue)
        {
            groupQuery = groupQuery.Where(group =>
                group.CompanyId == allowedCompanyId.Value);

            request.CompanyId = allowedCompanyId.Value;
        }

        var group = await groupQuery.FirstOrDefaultAsync();

        if (group is null)
        {
            return null;
        }

        var companyExists = await _context.Companies
            .AnyAsync(company => company.Id == request.CompanyId);

        if (!companyExists)
        {
            throw new KeyNotFoundException(
                "The selected company was not found.");
        }

        var groupName = request.Name.Trim();

        if (await _context.Groups.AnyAsync(existingGroup =>
            existingGroup.Id != id &&
            existingGroup.CompanyId == request.CompanyId &&
            existingGroup.Name == groupName))
        {
            throw new InvalidOperationException(
                "A group with this name already exists in the selected company.");
        }

        group.Name = groupName;
        group.Description = request.Description.Trim();
        group.CompanyId = request.CompanyId;
        group.IsActive = request.IsActive;

        await _context.SaveChangesAsync();

        return await GetRequiredGroupResponseAsync(group.Id);
    }

    public async Task<bool> DeleteGroupAsync(
        int id,
        int? allowedCompanyId = null)
    {
        var query = _context.Groups
            .Where(group => group.Id == id);

        if (allowedCompanyId.HasValue)
        {
            query = query.Where(group =>
                group.CompanyId == allowedCompanyId.Value);
        }

        var group = await query.FirstOrDefaultAsync();

        if (group is null)
        {
            return false;
        }

        var hasAssignedUsers = await _context.UserGroups
            .AnyAsync(userGroup => userGroup.GroupId == id);

        if (hasAssignedUsers)
        {
            return false;
        }

        _context.Groups.Remove(group);
        await _context.SaveChangesAsync();

        return true;
    }

    private async Task<GroupResponseDto> GetRequiredGroupResponseAsync(
        int id)
    {
        var group = await _context.Groups
            .AsNoTracking()
            .Include(group => group.Company)
            .FirstAsync(group => group.Id == id);

        return MapToResponse(group);
    }

    private static GroupResponseDto MapToResponse(Group group)
    {
        return new GroupResponseDto
        {
            Id = group.Id,
            Name = group.Name,
            Description = group.Description,
            IsActive = group.IsActive,
            CompanyId = group.CompanyId,
            CompanyName = group.Company.Name
        };
    }
}
