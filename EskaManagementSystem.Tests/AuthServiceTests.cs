using EskaManagementSystem.Data;
using EskaManagementSystem.Entities.Configurations;
using EskaManagementSystem.Entities.DTOs;
using EskaManagementSystem.Entities.DTOs.Auth;
using EskaManagementSystem.Entities.DTOs.Password;
using EskaManagementSystem.Models;
using EskaManagementSystem.Services;
using EskaManagementSystem.Services.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Xunit;

namespace EskaManagementSystem.Tests;

public class AuthServiceTests
{
    [Fact]
    public async Task LoginAsync_ReturnsTokenAndRole_ForValidCredentials()
    {
        var setup = await CreateServiceAsync(isActive: true, passwordExpiryDate: DateTime.UtcNow.AddDays(30));
        await using var connection = setup.Connection;
        await using var context = setup.Context;

        var result = await setup.Service.LoginAsync(new LoginRequestDto
        {
            Email = setup.User.Email,
            Password = "CorrectPass123"
        });

        Assert.NotNull(result);
        Assert.Equal("Admin", result.Role);
        Assert.Equal("test-token", result.Token);
        Assert.False(result.RequiresPasswordChange);
    }

    [Fact]
    public async Task LoginAsync_AcceptsEmailWithDifferentLetterCase()
    {
        var setup = await CreateServiceAsync(isActive: true, passwordExpiryDate: DateTime.UtcNow.AddDays(30));
        await using var connection = setup.Connection;
        await using var context = setup.Context;

        var result = await setup.Service.LoginAsync(new LoginRequestDto
        {
            Email = "TEST@EXAMPLE.COM",
            Password = "CorrectPass123"
        });

        Assert.NotNull(result);
        Assert.Equal("test-token", result.Token);
    }

    [Fact]
    public async Task LoginAsync_RequiresPasswordChange_WhenPasswordHasExpired()
    {
        var setup = await CreateServiceAsync(isActive: true, passwordExpiryDate: DateTime.UtcNow.AddDays(-1));
        await using var connection = setup.Connection;
        await using var context = setup.Context;

        var result = await setup.Service.LoginAsync(new LoginRequestDto
        {
            Email = setup.User.Email,
            Password = "CorrectPass123"
        });

        Assert.NotNull(result);
        Assert.True(result.RequiresPasswordChange);
        Assert.Empty(result.Token);
        Assert.Empty(result.Role);
    }

    [Fact]
    public async Task LoginAsync_RejectsInactiveAccount()
    {
        var setup = await CreateServiceAsync(isActive: false, passwordExpiryDate: DateTime.UtcNow.AddDays(30));
        await using var connection = setup.Connection;
        await using var context = setup.Context;

        var exception = await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            setup.Service.LoginAsync(new LoginRequestDto
            {
                Email = setup.User.Email,
                Password = "CorrectPass123"
            }));

        Assert.Contains("inactive", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData(true, false, "ESKA")]
    [InlineData(false, true, "Normal")]
    public async Task LoginAsync_MapsSupportedRolesCorrectly(
        bool isAdmin,
        bool systemUser,
        string expectedRole)
    {
        var setup = await CreateServiceAsync(
            isActive: true,
            passwordExpiryDate: DateTime.UtcNow.AddDays(30),
            isAdmin: isAdmin,
            systemUser: systemUser);
        await using var connection = setup.Connection;
        await using var context = setup.Context;

        var result = await setup.Service.LoginAsync(new LoginRequestDto
        {
            Email = setup.User.Email,
            Password = "CorrectPass123"
        });

        Assert.NotNull(result);
        Assert.Equal(expectedRole, result.Role);
    }

    [Fact]
    public async Task LoginAsync_ReturnsNull_ForIncorrectPassword()
    {
        var setup = await CreateServiceAsync(isActive: true, passwordExpiryDate: DateTime.UtcNow.AddDays(30));
        await using var connection = setup.Connection;
        await using var context = setup.Context;

        var result = await setup.Service.LoginAsync(new LoginRequestDto
        {
            Email = setup.User.Email,
            Password = "WrongPass123"
        });

        Assert.Null(result);
    }

    [Fact]
    public async Task LoginAsync_ReturnsNull_ForInvalidRoleCombination()
    {
        var setup = await CreateServiceAsync(
            isActive: true,
            passwordExpiryDate: DateTime.UtcNow.AddDays(30),
            isAdmin: false,
            systemUser: false);
        await using var connection = setup.Connection;
        await using var context = setup.Context;

        var result = await setup.Service.LoginAsync(new LoginRequestDto
        {
            Email = setup.User.Email,
            Password = "CorrectPass123"
        });

        Assert.Null(result);
    }

    [Fact]
    public async Task ChangePasswordAsync_UpdatesPasswordHashAndExpiryDate()
    {
        var setup = await CreateServiceAsync(isActive: true, passwordExpiryDate: DateTime.UtcNow.AddDays(30));
        await using var connection = setup.Connection;
        await using var context = setup.Context;
        var oldHash = setup.User.PasswordHash;
        var beforeChange = DateTime.UtcNow;

        var result = await setup.Service.ChangePasswordAsync(new ChangePasswordRequestDto
        {
            Email = setup.User.Email,
            CurrentPassword = "CorrectPass123",
            NewPassword = "NewSecurePass456"
        });

        var afterChange = DateTime.UtcNow;
        var verification = new PasswordHasher<User>().VerifyHashedPassword(
            setup.User, setup.User.PasswordHash, "NewSecurePass456");

        Assert.True(result);
        Assert.NotEqual(oldHash, setup.User.PasswordHash);
        Assert.Equal(PasswordVerificationResult.Success, verification);
        Assert.InRange(
            setup.User.PasswordExpiryDate,
            beforeChange.AddMonths(2),
            afterChange.AddMonths(2));
    }

    [Fact]
    public async Task ChangePasswordAsync_ReturnsFalse_WhenCurrentPasswordIsIncorrect()
    {
        var setup = await CreateServiceAsync(isActive: true, passwordExpiryDate: DateTime.UtcNow.AddDays(30));
        await using var connection = setup.Connection;
        await using var context = setup.Context;
        var originalHash = setup.User.PasswordHash;

        var result = await setup.Service.ChangePasswordAsync(new ChangePasswordRequestDto
        {
            Email = setup.User.Email,
            CurrentPassword = "WrongPass123",
            NewPassword = "NewSecurePass456"
        });

        Assert.False(result);
        Assert.Equal(originalHash, setup.User.PasswordHash);
    }

    [Fact]
    public async Task ChangePasswordAsync_PreventsReusingCurrentPassword()
    {
        var setup = await CreateServiceAsync(isActive: true, passwordExpiryDate: DateTime.UtcNow.AddDays(30));
        await using var connection = setup.Connection;
        await using var context = setup.Context;
        var originalHash = setup.User.PasswordHash;
        var originalExpiry = setup.User.PasswordExpiryDate;

        var result = await setup.Service.ChangePasswordAsync(new ChangePasswordRequestDto
        {
            Email = setup.User.Email,
            CurrentPassword = "CorrectPass123",
            NewPassword = "CorrectPass123"
        });

        Assert.False(result);
        Assert.Equal(originalHash, setup.User.PasswordHash);
        Assert.Equal(originalExpiry, setup.User.PasswordExpiryDate);
    }

    [Fact]
    public async Task ChangePasswordAsync_ReturnsFalse_ForUnknownEmail()
    {
        var setup = await CreateServiceAsync(isActive: true, passwordExpiryDate: DateTime.UtcNow.AddDays(30));
        await using var connection = setup.Connection;
        await using var context = setup.Context;

        var result = await setup.Service.ChangePasswordAsync(new ChangePasswordRequestDto
        {
            Email = "missing@example.com",
            CurrentPassword = "CorrectPass123",
            NewPassword = "NewSecurePass456"
        });

        Assert.False(result);
    }

    private static async Task<(SqliteConnection Connection, AppDBContext Context, AuthService Service, User User)>
        CreateServiceAsync(
            bool isActive,
            DateTime passwordExpiryDate,
            bool isAdmin = true,
            bool systemUser = true)
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<AppDBContext>()
            .UseSqlite(connection)
            .Options;

        var context = new AppDBContext(options);
        await context.Database.EnsureCreatedAsync();

        var passwordHasher = new PasswordHasher<User>();
        var user = new User
        {
            Name = "Test User",
            Email = "test@example.com",
            IsActive = isActive,
            IsAdmin = isAdmin,
            SystemUser = systemUser,
            PasswordExpiryDate = passwordExpiryDate
        };
        user.PasswordHash = passwordHasher.HashPassword(user, "CorrectPass123");

        context.Users.Add(user);
        await context.SaveChangesAsync();

        var tokenService = new FakeJwtTokenService();
        var jwtSettings = Options.Create(new JwtSettings
        {
            ExpirationInMinutes = 60
        });

        var service = new AuthService(context, passwordHasher, tokenService, jwtSettings);
        return (connection, context, service, user);
    }

    private sealed class FakeJwtTokenService : IJwtTokenService
    {
        public string GenerateToken(
            int userId,
            string email,
            string name,
            string role,
            int? companyId)
            => "test-token";
    }
}
