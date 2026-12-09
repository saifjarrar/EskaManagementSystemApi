using System.Text.RegularExpressions;
using EskaManagementSystem.Data;
using EskaManagementSystem.Entities.DTOs.Auth;
using EskaManagementSystem.Models;
using EskaManagementSystem.Services.Auth;
using EskaManagementSystem.Services.Email;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace EskaManagementSystem.Tests;

public class PasswordResetServiceTests
{
    [Fact]
    public async Task ResetPasswordAsync_ChangesPasswordAndConsumesOtp()
    {
        await using var setup = await CreateContextAsync();
        var user = CreateUser();
        setup.Context.Users.Add(user);
        await setup.Context.SaveChangesAsync();
        var email = new FakeEmailService();
        var service = CreateService(setup.Context, email);

        await service.RequestPasswordResetAsync(new ForgotPasswordRequestDto { Email = user.Email });
        var code = ExtractCode(email.Body);

        var result = await service.ResetPasswordAsync(new ResetPasswordRequestDto
        {
            Email = user.Email,
            Code = code,
            NewPassword = "ResetSecure456",
            ConfirmPassword = "ResetSecure456"
        });

        Assert.True(result);
        Assert.Equal(PasswordVerificationResult.Success,
            new PasswordHasher<User>().VerifyHashedPassword(user, user.PasswordHash, "ResetSecure456"));
        var storedToken = await setup.Context.PasswordResetTokens.SingleAsync(token => token.UserId == user.Id);
        Assert.True(storedToken.IsUsed);

        var reuseResult = await service.ResetPasswordAsync(new ResetPasswordRequestDto
        {
            Email = user.Email,
            Code = code,
            NewPassword = "AnotherSecure789",
            ConfirmPassword = "AnotherSecure789"
        });
        Assert.False(reuseResult);
    }

    [Fact]
    public async Task PasswordReset_AcceptsEmailWithDifferentLetterCase()
    {
        await using var setup = await CreateContextAsync();
        var user = CreateUser();
        setup.Context.Users.Add(user);
        await setup.Context.SaveChangesAsync();
        var email = new FakeEmailService();
        var service = CreateService(setup.Context, email);

        await service.RequestPasswordResetAsync(new ForgotPasswordRequestDto
        {
            Email = "RESET@EXAMPLE.COM"
        });

        var code = ExtractCode(email.Body);
        var result = await service.ResetPasswordAsync(new ResetPasswordRequestDto
        {
            Email = "RESET@EXAMPLE.COM",
            Code = code,
            NewPassword = "ResetSecure456",
            ConfirmPassword = "ResetSecure456"
        });

        Assert.True(result);
    }

    [Fact]
    public async Task ResetPasswordAsync_IncrementsAttemptsForIncorrectCode()
    {
        await using var setup = await CreateContextAsync();
        var user = CreateUser();
        setup.Context.Users.Add(user);
        await setup.Context.SaveChangesAsync();
        var email = new FakeEmailService();
        var service = CreateService(setup.Context, email);

        await service.RequestPasswordResetAsync(new ForgotPasswordRequestDto { Email = user.Email });
        var issuedCode = ExtractCode(email.Body);
        var wrongCode = issuedCode == "999999"
            ? "000000"
            : (int.Parse(issuedCode) + 1).ToString("D6");
        var result = await service.ResetPasswordAsync(new ResetPasswordRequestDto
        {
            Email = user.Email,
            Code = wrongCode,
            NewPassword = "ResetSecure456",
            ConfirmPassword = "ResetSecure456"
        });

        Assert.False(result);
        var token = await setup.Context.PasswordResetTokens.SingleAsync();
        Assert.Equal(1, token.Attempts);
        Assert.False(token.IsUsed);
    }

    [Fact]
    public async Task RequestPasswordResetAsync_DoesNotCreateTokenForUnknownEmail()
    {
        await using var setup = await CreateContextAsync();
        var email = new FakeEmailService();
        var service = CreateService(setup.Context, email);

        await service.RequestPasswordResetAsync(new ForgotPasswordRequestDto
        {
            Email = "unknown@example.com"
        });

        Assert.Empty(await setup.Context.PasswordResetTokens.ToListAsync());
        Assert.Null(email.Body);
    }

    [Fact]
    public async Task RequestPasswordResetAsync_MarksTokenUsedWhenEmailDeliveryFails()
    {
        await using var setup = await CreateContextAsync();
        var user = CreateUser();
        setup.Context.Users.Add(user);
        await setup.Context.SaveChangesAsync();
        var email = new FakeEmailService { ShouldFail = true };
        var service = CreateService(setup.Context, email);

        await service.RequestPasswordResetAsync(new ForgotPasswordRequestDto { Email = user.Email });

        var token = await setup.Context.PasswordResetTokens.SingleAsync();
        Assert.True(token.IsUsed);
    }

    [Fact]
    public async Task RequestPasswordResetAsync_StopsAfterHourlyRequestLimit()
    {
        await using var setup = await CreateContextAsync();
        var user = CreateUser();
        setup.Context.Users.Add(user);
        await setup.Context.SaveChangesAsync();
        var now = DateTime.UtcNow;
        for (var index = 0; index < 5; index++)
        {
            setup.Context.PasswordResetTokens.Add(new PasswordResetToken
            {
                UserId = user.Id,
                CodeHash = new string('A', 64),
                CreatedAt = now.AddMinutes(-2 - index),
                ExpiryDate = now.AddMinutes(3),
                IsUsed = true
            });
        }
        await setup.Context.SaveChangesAsync();
        var email = new FakeEmailService();
        var service = CreateService(setup.Context, email);

        await service.RequestPasswordResetAsync(new ForgotPasswordRequestDto { Email = user.Email });

        Assert.Equal(5, await setup.Context.PasswordResetTokens.CountAsync());
        Assert.Null(email.Body);
    }

    [Fact]
    public async Task ResetPasswordAsync_RejectsExpiredOtpAndConsumesIt()
    {
        await using var setup = await CreateContextAsync();
        var user = CreateUser();
        setup.Context.Users.Add(user);
        await setup.Context.SaveChangesAsync();
        var email = new FakeEmailService();
        var service = CreateService(setup.Context, email);
        await service.RequestPasswordResetAsync(new ForgotPasswordRequestDto { Email = user.Email });
        var code = ExtractCode(email.Body);
        var token = await setup.Context.PasswordResetTokens.SingleAsync();
        token.ExpiryDate = DateTime.UtcNow.AddMinutes(-1);
        await setup.Context.SaveChangesAsync();

        var result = await service.ResetPasswordAsync(new ResetPasswordRequestDto
        {
            Email = user.Email,
            Code = code,
            NewPassword = "ResetSecure456",
            ConfirmPassword = "ResetSecure456"
        });

        Assert.False(result);
        Assert.True(token.IsUsed);
    }

    private static PasswordResetService CreateService(AppDBContext context, FakeEmailService email)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["PasswordReset:CodePepper"] = "test-only-pepper-with-at-least-32-bytes"
            })
            .Build();

        return new PasswordResetService(
            context,
            email,
            new PasswordHasher<User>(),
            configuration,
            NullLogger<PasswordResetService>.Instance);
    }

    private static string ExtractCode(string? body)
    {
        Assert.NotNull(body);
        var match = Regex.Match(body, @"\b\d{6}\b");
        Assert.True(match.Success, "The test email should contain a six-digit OTP.");
        return match.Value;
    }

    private static User CreateUser()
    {
        var user = new User
        {
            Name = "Reset User",
            Email = "reset@example.com",
            IsActive = true,
            IsAdmin = false,
            SystemUser = true,
            PasswordExpiryDate = DateTime.UtcNow.AddMonths(2)
        };
        user.PasswordHash = new PasswordHasher<User>().HashPassword(user, "OriginalSecure123");
        return user;
    }

    private static async Task<TestContext> CreateContextAsync()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDBContext>().UseSqlite(connection).Options;
        var context = new AppDBContext(options);
        await context.Database.EnsureCreatedAsync();
        return new TestContext(connection, context);
    }

    private sealed class FakeEmailService : IEmailService
    {
        public string? Body { get; private set; }
        public bool ShouldFail { get; set; }

        public Task SendEmailAsync(string toEmail, string subject, string body)
        {
            Body = body;
            if (ShouldFail)
            {
                throw new InvalidOperationException("Simulated email delivery failure.");
            }

            return Task.CompletedTask;
        }
    }

    private sealed class TestContext(SqliteConnection connection, AppDBContext context) : IAsyncDisposable
    {
        public AppDBContext Context { get; } = context;
        public async ValueTask DisposeAsync()
        {
            await Context.DisposeAsync();
            await connection.DisposeAsync();
        }
    }
}
