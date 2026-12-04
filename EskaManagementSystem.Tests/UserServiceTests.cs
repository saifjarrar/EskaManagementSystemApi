using EskaManagementSystem.Data;
using EskaManagementSystem.Entities.DTOs.User;
using EskaManagementSystem.Models;
using EskaManagementSystem.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace EskaManagementSystem.Tests;

public class UserServiceTests
{
    [Fact]
    public async Task CreateUserAsync_CreatesUserWithNormalizedEmailAndHashedPassword()
    {
        await using var setup = await CreateContextAsync();
        var company = new Company { Name = "Acme" };
        setup.Context.Companies.Add(company);
        await setup.Context.SaveChangesAsync();
        var service = new UserService(setup.Context, new PasswordHasher<User>());

        var result = await service.CreateUserAsync(new CreateUserRequestDto
        {
            Name = "  Jane Doe  ",
            Email = "  JANE@EXAMPLE.COM ",
            Password = "StrongPass123",
            IsAdmin = false,
            SystemUser = true,
            CompanyId = company.Id
        });

        var savedUser = await setup.Context.Users.SingleAsync();
        Assert.Equal("Jane Doe", result.Name);
        Assert.Equal("jane@example.com", savedUser.Email);
        Assert.NotEqual("StrongPass123", savedUser.PasswordHash);
        Assert.Equal(PasswordVerificationResult.Success,
            new PasswordHasher<User>().VerifyHashedPassword(savedUser, savedUser.PasswordHash, "StrongPass123"));
        Assert.Equal(company.Id, result.CompanyId);
    }

    [Fact]
    public async Task CreateUserAsync_RejectsDuplicateNameWithinSameCompany()
    {
        await using var setup = await CreateContextAsync();
        var company = new Company { Name = "Acme" };
        setup.Context.Companies.Add(company);
        await setup.Context.SaveChangesAsync();
        setup.Context.Users.Add(CreateUser("Existing User", "existing@example.com", company.Id));
        await setup.Context.SaveChangesAsync();
        var service = new UserService(setup.Context, new PasswordHasher<User>());

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.CreateUserAsync(
            new CreateUserRequestDto
            {
                Name = "Existing User",
                Email = "new@example.com",
                Password = "StrongPass123",
                IsAdmin = false,
                SystemUser = true,
                CompanyId = company.Id
            }));
    }

    [Fact]
    public async Task CreateUserAsync_RejectsDuplicateEmailIgnoringCase()
    {
        await using var setup = await CreateContextAsync();
        var company = new Company { Name = "Acme" };
        setup.Context.Companies.Add(company);
        await setup.Context.SaveChangesAsync();
        setup.Context.Users.Add(CreateUser("Existing User", "existing@example.com", company.Id));
        await setup.Context.SaveChangesAsync();
        var service = new UserService(setup.Context, new PasswordHasher<User>());

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.CreateUserAsync(
            new CreateUserRequestDto
            {
                Name = "Another User",
                Email = " EXISTING@EXAMPLE.COM ",
                Password = "StrongPass123",
                IsAdmin = false,
                SystemUser = true,
                CompanyId = company.Id
            }));
    }

    [Fact]
    public async Task CreateUserAsync_RejectsInvalidRoleCombination()
    {
        await using var setup = await CreateContextAsync();
        var service = new UserService(setup.Context, new PasswordHasher<User>());

        await Assert.ThrowsAsync<ArgumentException>(() => service.CreateUserAsync(
            new CreateUserRequestDto
            {
                Name = "Invalid User",
                Email = "invalid@example.com",
                Password = "StrongPass123",
                IsAdmin = false,
                SystemUser = false
            }));
    }

    [Fact]
    public async Task CreateUserAsync_RequiresCompanyForAdminAndNormalUsers()
    {
        await using var setup = await CreateContextAsync();
        var service = new UserService(setup.Context, new PasswordHasher<User>());

        await Assert.ThrowsAsync<ArgumentException>(() => service.CreateUserAsync(
            new CreateUserRequestDto
            {
                Name = "Normal User",
                Email = "normal@example.com",
                Password = "StrongPass123",
                IsAdmin = false,
                SystemUser = true,
                CompanyId = null
            }));
    }

    [Fact]
    public async Task DeleteUserAsync_ReturnsFalseWhenUserDoesNotExist()
    {
        await using var setup = await CreateContextAsync();
        var service = new UserService(setup.Context, new PasswordHasher<User>());

        var result = await service.DeleteUserAsync(999);

        Assert.False(result);
    }

    private static User CreateUser(string name, string email, int companyId)
    {
        var user = new User
        {
            Name = name,
            Email = email,
            IsActive = true,
            IsAdmin = false,
            SystemUser = true,
            CompanyId = companyId,
            PasswordExpiryDate = DateTime.UtcNow.AddMonths(2)
        };
        user.PasswordHash = new PasswordHasher<User>().HashPassword(user, "StrongPass123");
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
