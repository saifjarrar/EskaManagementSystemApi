using EskaManagementSystem.Data;
using EskaManagementSystem.Entities.Configurations;
using EskaManagementSystem.Entities.DTOs.Auth;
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

    private static async Task<(SqliteConnection Connection, AppDBContext Context, AuthService Service, User User)>
        CreateServiceAsync(bool isActive, DateTime passwordExpiryDate)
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
            IsAdmin = true,
            SystemUser = true,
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
        public string GenerateToken(int userId, string email, string name, string role)
            => "test-token";
    }
}
