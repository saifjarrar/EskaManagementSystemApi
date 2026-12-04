using EskaManagementSystem.Data;
using EskaManagementSystem.Entities.DTOs.Company;
using EskaManagementSystem.Entities.DTOs.Group;
using EskaManagementSystem.Models;
using EskaManagementSystem.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace EskaManagementSystem.Tests;

public class CompanyAndGroupServiceTests
{
    [Fact]
    public async Task CreateCompanyAsync_TrimsFieldsAndCreatesCompany()
    {
        await using var setup = await CreateContextAsync();
        var service = new CompanyService(setup.Context);

        var result = await service.CreateCompanyAsync(new CreateCompanyRequestDto
        {
            Name = "  Acme Ltd  ",
            Email = "  info@acme.com  ",
            PhoneNumber = " 123456 "
        });

        Assert.Equal("Acme Ltd", result.Name);
        Assert.Equal("info@acme.com", result.Email);
        Assert.Equal("123456", result.PhoneNumber);
        Assert.True(result.IsActive);
    }

    [Fact]
    public async Task CreateCompanyAsync_RejectsDuplicateCompanyName()
    {
        await using var setup = await CreateContextAsync();
        setup.Context.Companies.Add(new Company { Name = "Acme" });
        await setup.Context.SaveChangesAsync();
        var service = new CompanyService(setup.Context);

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.CreateCompanyAsync(
            new CreateCompanyRequestDto { Name = "Acme" }));
    }

    [Fact]
    public async Task DeleteCompanyAsync_PreventsDeletionWhenCompanyHasUsers()
    {
        await using var setup = await CreateContextAsync();
        var company = new Company { Name = "Acme" };
        setup.Context.Companies.Add(company);
        await setup.Context.SaveChangesAsync();
        setup.Context.Users.Add(new User
        {
            Name = "Jane",
            Email = "jane@example.com",
            PasswordHash = "hash",
            PasswordExpiryDate = DateTime.UtcNow.AddMonths(2),
            CompanyId = company.Id,
            IsAdmin = false,
            SystemUser = true
        });
        await setup.Context.SaveChangesAsync();
        var service = new CompanyService(setup.Context);

        var result = await service.DeleteCompanyAsync(company.Id);

        Assert.False(result);
        Assert.True(await setup.Context.Companies.AnyAsync(x => x.Id == company.Id));
    }

    [Fact]
    public async Task CreateGroupAsync_RejectsDuplicateNameWithinCompany()
    {
        await using var setup = await CreateContextAsync();
        var company = new Company { Name = "Acme" };
        setup.Context.Companies.Add(company);
        await setup.Context.SaveChangesAsync();
        setup.Context.Groups.Add(new Group
        {
            Name = "Support",
            Description = "Support team",
            CompanyId = company.Id
        });
        await setup.Context.SaveChangesAsync();
        var service = new GroupService(setup.Context);

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.CreateGroupAsync(
            new CreateGroupRequestDto
            {
                Name = "Support",
                Description = "Duplicate",
                CompanyId = company.Id
            }));
    }

    [Fact]
    public async Task CreateGroupAsync_RejectsUnknownCompany()
    {
        await using var setup = await CreateContextAsync();
        var service = new GroupService(setup.Context);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => service.CreateGroupAsync(
            new CreateGroupRequestDto
            {
                Name = "Support",
                Description = "",
                CompanyId = 999
            }));
    }

    [Fact]
    public async Task DeleteGroupAsync_PreventsDeletionWhenUsersAreAssigned()
    {
        await using var setup = await CreateContextAsync();
        var company = new Company { Name = "Acme" };
        setup.Context.Companies.Add(company);
        await setup.Context.SaveChangesAsync();
        var user = new User
        {
            Name = "Jane",
            Email = "jane@example.com",
            PasswordHash = "hash",
            PasswordExpiryDate = DateTime.UtcNow.AddMonths(2),
            CompanyId = company.Id,
            IsAdmin = false,
            SystemUser = true
        };
        var group = new Group { Name = "Support", Description = "", CompanyId = company.Id };
        setup.Context.AddRange(user, group);
        await setup.Context.SaveChangesAsync();
        setup.Context.UserGroups.Add(new UserGroup { UserId = user.Id, GroupId = group.Id });
        await setup.Context.SaveChangesAsync();
        var service = new GroupService(setup.Context);

        var result = await service.DeleteGroupAsync(group.Id);

        Assert.False(result);
        Assert.True(await setup.Context.Groups.AnyAsync(x => x.Id == group.Id));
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
