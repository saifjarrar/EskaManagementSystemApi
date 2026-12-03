using EskaManagementSystem.Entities.DTOs.Report;

namespace EskaManagementSystem.Services.Interfaces;

public interface IReportService
{
    Task<List<UserGroupsReportItemDto>> GetUsersGroupsReportAsync(
        int? companyId,
        string? search);
}
