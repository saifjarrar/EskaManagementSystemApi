using EskaManagementSystem.Entities.Configurations;
using EskaManagementSystem.Data;
using EskaManagementSystem.Entities.DTOs.Auth;
using EskaManagementSystem.Models;
using EskaManagementSystem.Services.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using EskaManagementSystem.Entities.DTOs.Password;

namespace EskaManagementSystem.Services;

public class AuthService : IAuthService
{
    private readonly AppDBContext _context;
    private readonly IPasswordHasher<User> _passwordHasher;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly JwtSettings _jwtSettings;

    public AuthService(
        AppDBContext context,
        IPasswordHasher<User> passwordHasher,
        IJwtTokenService jwtTokenService,
        IOptions<JwtSettings> jwtSettings)
    {
        _context = context;
        _passwordHasher = passwordHasher;
        _jwtTokenService = jwtTokenService;
        _jwtSettings = jwtSettings.Value;
    }

    public async Task<LoginResponseDto?> LoginAsync(
        LoginRequestDto request)
    {
        var email = request.Email.Trim().ToLowerInvariant();

        var user = await _context.Users
            .SingleOrDefaultAsync(user => user.Email == email);

        if (user is null)
        {
            return null;
        }

        if (!user.IsActive)
        {
            throw new UnauthorizedAccessException(
                "This account is inactive. Please contact your administrator.");
        }

        var passwordVerificationResult =
            _passwordHasher.VerifyHashedPassword(
                user,
                user.PasswordHash,
                request.Password);

        if (passwordVerificationResult ==
            PasswordVerificationResult.Failed)
        {
            return null;
        }

        if (passwordVerificationResult ==
            PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash = _passwordHasher.HashPassword(
                user,
                request.Password);

            await _context.SaveChangesAsync();
        }

        var role = (user.IsAdmin, user.SystemUser) switch
        {
            (true, false) => "ESKA",
            (true, true) => "Admin",
            (false, true) => "Normal",
            _ => null
        };

        if (role is null)
        {
            return null;
        }

        if (user.PasswordExpiryDate <= DateTime.UtcNow)
        {
            return new LoginResponseDto
            {
                RequiresPasswordChange = true,
                Username = user.Email,
                Name = user.Name
            };
        }

        var token = _jwtTokenService.GenerateToken(
            user.Id,
            user.Email,
            user.Name,
            role,
            user.CompanyId);

        return new LoginResponseDto
        {
            Token = token,
            Username = user.Email,
            Name = user.Name,
            Role = role,
            TokenExpiration = DateTime.UtcNow.AddMinutes(
                _jwtSettings.ExpirationInMinutes)
        };
    }

    public async Task<bool> ChangePasswordAsync(
        ChangePasswordRequestDto request)
    {
        var email = request.Email.Trim().ToLowerInvariant();

        var user = await _context.Users
            .SingleOrDefaultAsync(user => user.Email == email);

        if (user is null || !user.IsActive)
        {
            return false;
        }

        var verificationResult =
            _passwordHasher.VerifyHashedPassword(
                user,
                user.PasswordHash,
                request.CurrentPassword);

        if (verificationResult ==
            PasswordVerificationResult.Failed)
        {
            return false;
        }

        var newPasswordVerificationResult =
            _passwordHasher.VerifyHashedPassword(
                user,
                user.PasswordHash,
                request.NewPassword);

        if (newPasswordVerificationResult !=
            PasswordVerificationResult.Failed)
        {
            return false;
        }

        user.PasswordHash = _passwordHasher.HashPassword(
            user,
            request.NewPassword);

        user.PasswordExpiryDate = DateTime.UtcNow.AddMonths(2);

        await _context.SaveChangesAsync();

        return true;
    }
}
