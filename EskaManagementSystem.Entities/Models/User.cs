using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EskaManagementSystem.Models;

[Table("CSR_USERS")]
public class User
{
    [Key]
    public int Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [MaxLength(254)]
    public string Email { get; set; } = string.Empty;

    [MaxLength(20)]
    public string? PhoneNumber { get; set; }

    [Required]
    public string PasswordHash { get; set; } = string.Empty;

    public DateTime PasswordExpiryDate { get; set; }

    public bool IsActive { get; set; } = true;

    public bool IsAdmin { get; set; }

    public bool SystemUser { get; set; }

    public int? CompanyId { get; set; }

    public Company? Company { get; set; }

    public ICollection<UserGroup> UserGroups { get; set; } = [];
}