
namespace EskaManagementSystem.Services.Interfaces;

public interface IJwtTokenService
{
    string GenerateToken(
        int userId,
        string email,
        string name,
        string role,
        int? companyId);
}
