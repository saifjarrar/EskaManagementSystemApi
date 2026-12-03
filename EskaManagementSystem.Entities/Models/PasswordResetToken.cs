using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EskaManagementSystem.Models;

[Table("CSR_PASSWORD_RESET_TOKENS")]
public class PasswordResetToken
{
    [Key]
    public int Id { get; set; }

    [Required]
    public int UserId { get; set; }

    [ForeignKey(nameof(UserId))]
    public User User { get; set; } = null!;

    [Required]
    [MaxLength(64)]
    public string CodeHash { get; set; } = string.Empty;

    public DateTime ExpiryDate { get; set; }

    public int Attempts { get; set; }

    public bool IsUsed { get; set; }

    public DateTime CreatedAt { get; set; }
}
