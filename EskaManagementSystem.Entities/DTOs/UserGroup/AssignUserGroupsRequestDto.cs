using System.ComponentModel.DataAnnotations;

namespace EskaManagementSystem.Entities.DTOs.UserGroup;

public class AssignUserGroupsRequestDto
{
    [Required]
    public List<int> GroupIds { get; set; } = [];
}
