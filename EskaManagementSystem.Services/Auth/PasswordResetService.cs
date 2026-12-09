using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using EskaManagementSystem.Data;
using EskaManagementSystem.Entities.DTOs.Auth;
using EskaManagementSystem.Models;
using EskaManagementSystem.Services.Email;
using EskaManagementSystem.Services.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace EskaManagementSystem.Services.Auth;

public sealed class PasswordResetService : IPasswordResetService
{
    private const int MaximumAttempts = 5;
    private const int MaximumRequestsPerHour = 5;
    private static readonly TimeSpan RequestCooldown = TimeSpan.FromMinutes(1);

    private readonly AppDBContext _context;
    private readonly IEmailService _emailService;
    private readonly IPasswordHasher<User> _passwordHasher;
    private readonly ILogger<PasswordResetService> _logger;
    private readonly byte[] _codePepper;

    public PasswordResetService(
        AppDBContext context,
        IEmailService emailService,
        IPasswordHasher<User> passwordHasher,
        IConfiguration configuration,
        ILogger<PasswordResetService> logger)
    {
        _context = context;
        _emailService = emailService;
        _passwordHasher = passwordHasher;
        _logger = logger;

        var pepper = configuration["PasswordReset:CodePepper"];
        if (string.IsNullOrWhiteSpace(pepper) || Encoding.UTF8.GetByteCount(pepper) < 32)
        {
            throw new InvalidOperationException(
                "Password reset code pepper is missing or too short. Configure PasswordReset:CodePepper using User Secrets.");
        }

        _codePepper = Encoding.UTF8.GetBytes(pepper);
    }

    public async Task RequestPasswordResetAsync(ForgotPasswordRequestDto request)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await _context.Users
            .SingleOrDefaultAsync(x => x.Email == email && x.IsActive);

        // Always return the same response, whether the account exists or not.
        if (user is null)
        {
            return;
        }

        var now = DateTime.UtcNow;
        var recentTokens = _context.PasswordResetTokens
            .Where(x => x.UserId == user.Id && x.CreatedAt >= now.AddHours(-1));

        var lastRequest = await _context.PasswordResetTokens
            .Where(x => x.UserId == user.Id)
            .OrderByDescending(x => x.CreatedAt)
            .Select(x => (DateTime?)x.CreatedAt)
            .FirstOrDefaultAsync();

        if (lastRequest.HasValue && now - lastRequest.Value < RequestCooldown)
        {
            return;
        }

        if (await recentTokens.CountAsync() >= MaximumRequestsPerHour)
        {
            return;
        }

        var previousTokens = await _context.PasswordResetTokens
            .Where(x => x.UserId == user.Id && !x.IsUsed)
            .ToListAsync();

        foreach (var previousToken in previousTokens)
        {
            previousToken.IsUsed = true;
        }

        var code = RandomNumberGenerator.GetInt32(100000, 1000000)
            .ToString(CultureInfo.InvariantCulture);

        var resetToken = new PasswordResetToken
        {
            UserId = user.Id,
            CodeHash = HashCode(user.Id, code),
            CreatedAt = now,
            ExpiryDate = now.AddMinutes(5),
            Attempts = 0,
            IsUsed = false
        };

        _context.PasswordResetTokens.Add(resetToken);
        await _context.SaveChangesAsync();

        var body = $"""
            Hello {user.Name},

            Your Eska Management password reset code is: {code}

            This code expires in 5 minutes and can only be used once.
            If you did not request this code, you can ignore this email.

            Eska Management
            """;

        try
        {
            await _emailService.SendEmailAsync(
                user.Email,
                "Eska Management - Password Reset Code",
                body);
        }
        catch (Exception exception)
        {
            resetToken.IsUsed = true;
            await _context.SaveChangesAsync();

            // Do not log the OTP or expose whether the email address exists.
            _logger.LogError(
                exception,
                "Failed to send a password reset email for user ID {UserId}.",
                user.Id);
        }
    }

    public async Task<bool> ResetPasswordAsync(ResetPasswordRequestDto request)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await _context.Users
            .SingleOrDefaultAsync(x => x.Email == email && x.IsActive);

        if (user is null)
        {
            return false;
        }

        var resetToken = await _context.PasswordResetTokens
            .Where(x => x.UserId == user.Id && !x.IsUsed)
            .OrderByDescending(x => x.CreatedAt)
            .FirstOrDefaultAsync();

        if (resetToken is null)
        {
            return false;
        }

        var now = DateTime.UtcNow;
        if (resetToken.ExpiryDate <= now || resetToken.Attempts >= MaximumAttempts)
        {
            resetToken.IsUsed = true;
            await _context.SaveChangesAsync();
            return false;
        }

        var expectedHash = HashCode(user.Id, request.Code.Trim());
        var expectedBytes = Convert.FromHexString(expectedHash);
        var storedBytes = Convert.FromHexString(resetToken.CodeHash);

        if (!CryptographicOperations.FixedTimeEquals(expectedBytes, storedBytes))
        {
            resetToken.Attempts++;

            if (resetToken.Attempts >= MaximumAttempts)
            {
                resetToken.IsUsed = true;
            }

            await _context.SaveChangesAsync();
            return false;
        }

        var newPasswordVerificationResult =
            _passwordHasher.VerifyHashedPassword(
                user,
                user.PasswordHash,
                request.NewPassword);

        if (newPasswordVerificationResult != PasswordVerificationResult.Failed)
        {
            return false;
        }

        user.PasswordHash = _passwordHasher.HashPassword(
            user,
            request.NewPassword);

        user.PasswordExpiryDate = now.AddMonths(2);
        resetToken.IsUsed = true;

        var otherTokens = await _context.PasswordResetTokens
            .Where(x => x.UserId == user.Id && !x.IsUsed && x.Id != resetToken.Id)
            .ToListAsync();

        foreach (var otherToken in otherTokens)
        {
            otherToken.IsUsed = true;
        }

        await _context.SaveChangesAsync();
        return true;
    }

    private string HashCode(int userId, string code)
    {
        var payload = Encoding.UTF8.GetBytes($"{userId}:{code}");
        var hash = HMACSHA256.HashData(_codePepper, payload);
        return Convert.ToHexString(hash);
    }
}
