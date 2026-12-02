using EskaManagementSystem.Data;
using EskaManagementSystem.DTOs.Auth;
using EskaManagementSystem.Services.Interfaces;
using Microsoft.AspNetCore.Identity;
using EskaManagementSystem.Models;
namespace EskaManagementSystem.Services;

public class AuthService : IAuthService
{
    private readonly AppDBContext _context;
    public readonly IPasswordHasher<User> _passwordHasher;

    public AuthService(AppDBContext context, IPasswordHasher<User> passwordHasher)
    {
        _context = context;
        _passwordHasher = passwordHasher;
    }

    public async Task<LoginResponseDto?> LoginAsync(LoginRequestDto request)
    {
        // Login logic will be implemented here.
        throw new NotImplementedException();
    }
}