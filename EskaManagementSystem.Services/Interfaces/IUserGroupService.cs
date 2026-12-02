using EskaManagementSystem.Entities.DTOs.UserGroup;

namespace EskaManagementSystem.Services.Interfaces;

public interface IUserGroupService
{
    Task<UserGroupsResponseDto?> GetUserGroupsAsync(int userId);

    Task<UserGroupsResponseDto?> AssignUserGroupsAsync(
        int userId,
        AssignUserGroupsRequestDto request);
}
