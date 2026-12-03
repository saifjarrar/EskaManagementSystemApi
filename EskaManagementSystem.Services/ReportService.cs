using EskaManagementSystem.Data;
using EskaManagementSystem.Entities.DTOs.Report;
using EskaManagementSystem.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EskaManagementSystem.Services;

public class ReportService : IReportService
{
    private readonly AppDBContext _context;

    public ReportService(AppDBContext context)
    {
        _context = context;
    }

    public async Task<List<UserGroupsReportItemDto>> GetUsersGroupsReportAsync(
        int? companyId,
        string? search)
    {
        var query = _context.Users
            .AsNoTracking()
            .Include(user => user.Company)
            .Include(user => user.UserGroups)
                .ThenInclude(userGroup => userGroup.Group)
            .AsQueryable();

        if (companyId.HasValue)
        {
            query = query.Where(user => user.CompanyId == companyId.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(user =>
                user.Name.Contains(term) ||
                user.Email.Contains(term) ||
                (user.Company != null && user.Company.Name.Contains(term)) ||
                user.UserGroups.Any(userGroup =>
                    userGroup.Group.Name.Contains(term)));
        }

        var users = await query
            .OrderBy(user => user.Company == null ? string.Empty : user.Company.Name)
            .ThenBy(user => user.Name)
            .ToListAsync();

        return users.Select(user => new UserGroupsReportItemDto
        {
            UserId = user.Id,
            UserName = user.Name,
            Email = user.Email,
            CompanyName = user.Company?.Name,
            GroupNames = user.UserGroups
                .Where(userGroup => userGroup.Group != null)
                .Select(userGroup => userGroup.Group.Name)
                .OrderBy(name => name)
                .ToList()
        }).ToList();
    }
}
