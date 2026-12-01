using EskaManagementSystem.Data;
using EskaManagementSystem.DTOs.Auth;
using EskaManagementSystem.Services.Interfaces;

namespace EskaManagementSystem.Services;

public class AuthService : IAuthService
{
    private readonly AppDBContext _context;

    public AuthService(AppDBContext context)
    {
        _context = context;
    }

    public async Task<LoginResponseDto?> LoginAsync(LoginRequestDto request)
    {
        // Login logic will be implemented here.
        throw new NotImplementedException();
    }
}