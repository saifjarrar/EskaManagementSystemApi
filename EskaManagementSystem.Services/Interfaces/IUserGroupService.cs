using EskaManagementSystem.Entities.DTOs.UserGroup;

namespace EskaManagementSystem.Services.Interfaces;

public interface IUserGroupService
{
    Task<UserGroupsResponseDto?> GetUserGroupsAsync(
        int userId,
        int? allowedCompanyId = null);

    Task<UserGroupsResponseDto?> AssignUserGroupsAsync(
        int userId,
        AssignUserGroupsRequestDto request,
        int? allowedCompanyId = null);
}
