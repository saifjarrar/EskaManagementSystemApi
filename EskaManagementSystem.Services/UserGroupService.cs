using EskaManagementSystem.Data;
using EskaManagementSystem.Entities.DTOs.UserGroup;
using EskaManagementSystem.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EskaManagementSystem.Services;

public class UserGroupService : IUserGroupService
{
    private readonly AppDBContext _context;

    public UserGroupService(AppDBContext context)
    {
        _context = context;
    }

    public async Task<UserGroupsResponseDto?> GetUserGroupsAsync(int userId)
    {
        var user = await _context.Users
            .AsNoTracking()
            .Include(user => user.Company)
            .Include(user => user.UserGroups)
                .ThenInclude(userGroup => userGroup.Group)
                    .ThenInclude(group => group.Company)
            .FirstOrDefaultAsync(user => user.Id == userId);

        return user is null ? null : MapResponse(user);
    }

    public async Task<UserGroupsResponseDto?> AssignUserGroupsAsync(
        int userId,
        AssignUserGroupsRequestDto request)
    {
        var user = await _context.Users
            .Include(user => user.Company)
            .Include(user => user.UserGroups)
            .FirstOrDefaultAsync(user => user.Id == userId);

        if (user is null)
        {
            return null;
        }

        if (user.CompanyId is null)
        {
            throw new InvalidOperationException(
                "This user is not assigned to a company and cannot be assigned to company groups.");
        }

        var groupIds = request.GroupIds.Distinct().ToList();

        var groups = await _context.Groups
            .Include(group => group.Company)
            .Where(group => groupIds.Contains(group.Id))
            .ToListAsync();

        if (groups.Count != groupIds.Count)
        {
            var missingIds = groupIds.Except(groups.Select(group => group.Id));
            throw new KeyNotFoundException(
                $"The following group IDs were not found: {string.Join(", ", missingIds)}.");
        }

        if (groups.Any(group => group.CompanyId != user.CompanyId))
        {
            throw new InvalidOperationException(
                "A user can only be assigned to groups that belong to the same company.");
        }

        _context.UserGroups.RemoveRange(user.UserGroups);

        foreach (var group in groups)
        {
            user.UserGroups.Add(new Models.UserGroup
            {
                UserId = user.Id,
                GroupId = group.Id
            });
        }

        await _context.SaveChangesAsync();

        user.UserGroups = groups.Select(group => new Models.UserGroup
        {
            UserId = user.Id,
            GroupId = group.Id,
            Group = group
        }).ToList();

        return MapResponse(user);
    }

    private static UserGroupsResponseDto MapResponse(Models.User user)
    {
        return new UserGroupsResponseDto
        {
            UserId = user.Id,
            UserName = user.Name,
            Email = user.Email,
            CompanyId = user.CompanyId,
            CompanyName = user.Company?.Name,
            Groups = user.UserGroups
                .Where(userGroup => userGroup.Group is not null)
                .Select(userGroup => new UserGroupItemDto
                {
                    GroupId = userGroup.Group.Id,
                    GroupName = userGroup.Group.Name,
                    Description = userGroup.Group.Description,
                    IsActive = userGroup.Group.IsActive,
                    CompanyId = userGroup.Group.CompanyId,
                    CompanyName = userGroup.Group.Company?.Name ?? string.Empty
                })
                .OrderBy(group => group.GroupName)
                .ToList()
        };
    }
}
