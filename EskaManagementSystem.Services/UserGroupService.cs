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

    public async Task<UserGroupsResponseDto?> GetUserGroupsAsync(
        int userId,
        int? allowedCompanyId = null)
    {
        var query = _context.Users
            .AsNoTracking()
            .Include(user => user.Company)
            .Include(user => user.UserGroups)
                .ThenInclude(userGroup => userGroup.Group)
                    .ThenInclude(group => group.Company)
            .Where(user => user.Id == userId);

        if (allowedCompanyId.HasValue)
        {
            query = query.Where(user =>
                user.CompanyId == allowedCompanyId.Value &&
                !user.IsAdmin &&
                user.SystemUser);
        }

        var user = await query.FirstOrDefaultAsync();

        return user is null ? null : MapResponse(user);
    }

    public async Task<UserGroupsResponseDto?> AssignUserGroupsAsync(
        int userId,
        AssignUserGroupsRequestDto request,
        int? allowedCompanyId = null)
    {
        var userQuery = _context.Users
            .Include(user => user.Company)
            .Include(user => user.UserGroups)
            .Where(user => user.Id == userId);

        if (allowedCompanyId.HasValue)
        {
            userQuery = userQuery.Where(user =>
                user.CompanyId == allowedCompanyId.Value &&
                !user.IsAdmin &&
                user.SystemUser);
        }

        var user = await userQuery.FirstOrDefaultAsync();

        if (user is null)
        {
            return null;
        }

        var groupIds = request.GroupIds.Distinct().ToList();

        if (groupIds.Count > 0 && (user.IsAdmin || !user.SystemUser))
        {
            throw new InvalidOperationException(
                "Only normal users can be assigned to groups.");
        }

        if (groupIds.Count > 0 && !user.CompanyId.HasValue)
        {
            throw new InvalidOperationException(
                "This user is not assigned to a company and cannot be assigned to company groups.");
        }

        var groupsQuery = _context.Groups
            .Include(group => group.Company)
            .Where(group => groupIds.Contains(group.Id));

        // A company admin must not be able to distinguish groups belonging
        // to another company from groups that do not exist.
        if (allowedCompanyId.HasValue)
        {
            groupsQuery = groupsQuery.Where(group =>
                group.CompanyId == allowedCompanyId.Value);
        }

        var groups = await groupsQuery.ToListAsync();

        if (groups.Count != groupIds.Count)
        {
            var missingIds = groupIds.Except(groups.Select(group => group.Id));
            throw new KeyNotFoundException(
                $"The following group IDs were not found: {string.Join(", ", missingIds)}.");
        }

        if (groups.Any(group => !group.IsActive))
        {
            throw new InvalidOperationException(
                "Only active groups can be assigned to users.");
        }

        if (groups.Any(group => group.CompanyId != user.CompanyId!.Value))
        {
            throw new InvalidOperationException(
                "A user can only be assigned to groups that belong to the same company.");
        }

        _context.UserGroups.RemoveRange(user.UserGroups);
        user.UserGroups.Clear();

        foreach (var group in groups)
        {
            user.UserGroups.Add(new Models.UserGroup
            {
                UserId = user.Id,
                GroupId = group.Id,
                Group = group
            });
        }

        await _context.SaveChangesAsync();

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
