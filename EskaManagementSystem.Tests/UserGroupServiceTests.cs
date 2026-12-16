using EskaManagementSystem.Data;
using EskaManagementSystem.Entities.DTOs.UserGroup;
using EskaManagementSystem.Models;
using EskaManagementSystem.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace EskaManagementSystem.Tests;

public class UserGroupServiceTests
{
    [Fact]
    public async Task AssignUserGroupsAsync_AssignsDistinctGroupsFromSameCompany()
    {
        await using var setup = await CreateContextAsync();
        var company = new Company { Name = "Acme" };
        setup.Context.Companies.Add(company);
        await setup.Context.SaveChangesAsync();
        var user = CreateUser(company.Id);
        var first = new Group { Name = "Support", CompanyId = company.Id };
        var second = new Group { Name = "Sales", CompanyId = company.Id };
        setup.Context.AddRange(user, first, second);
        await setup.Context.SaveChangesAsync();
        var service = new UserGroupService(setup.Context);

        var result = await service.AssignUserGroupsAsync(user.Id, new AssignUserGroupsRequestDto
        {
            GroupIds = [first.Id, second.Id, first.Id]
        });

        Assert.NotNull(result);
        Assert.Equal(2, result.Groups.Count);
        Assert.Contains(result.Groups, group => group.GroupId == first.Id);
        Assert.Contains(result.Groups, group => group.GroupId == second.Id);
        Assert.Equal(2, await setup.Context.UserGroups.CountAsync());
    }

    [Fact]
    public async Task AssignUserGroupsAsync_RejectsGroupFromAnotherCompany()
    {
        await using var setup = await CreateContextAsync();
        var firstCompany = new Company { Name = "Acme" };
        var secondCompany = new Company { Name = "Globex" };
        setup.Context.AddRange(firstCompany, secondCompany);
        await setup.Context.SaveChangesAsync();
        var user = CreateUser(firstCompany.Id);
        var foreignGroup = new Group { Name = "Foreign", CompanyId = secondCompany.Id };
        setup.Context.AddRange(user, foreignGroup);
        await setup.Context.SaveChangesAsync();
        var service = new UserGroupService(setup.Context);

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.AssignUserGroupsAsync(
            user.Id, new AssignUserGroupsRequestDto { GroupIds = [foreignGroup.Id] }));

        Assert.Empty(await setup.Context.UserGroups.ToListAsync());
    }

    [Fact]
    public async Task AssignUserGroupsAsync_RejectsUnknownGroupIds()
    {
        await using var setup = await CreateContextAsync();
        var company = new Company { Name = "Acme" };
        setup.Context.Companies.Add(company);
        await setup.Context.SaveChangesAsync();
        var user = CreateUser(company.Id);
        setup.Context.Users.Add(user);
        await setup.Context.SaveChangesAsync();
        var service = new UserGroupService(setup.Context);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => service.AssignUserGroupsAsync(
            user.Id, new AssignUserGroupsRequestDto { GroupIds = [12345] }));
    }

    [Fact]
    public async Task AssignUserGroupsAsync_ReturnsNullForUnknownUser()
    {
        await using var setup = await CreateContextAsync();
        var service = new UserGroupService(setup.Context);

        var result = await service.AssignUserGroupsAsync(
            12345, new AssignUserGroupsRequestDto { GroupIds = [] });

        Assert.Null(result);
    }

    [Fact]
    public async Task AssignUserGroupsAsync_RejectsInactiveGroups()
    {
        await using var setup = await CreateContextAsync();
        var company = new Company { Name = "Acme" };
        setup.Context.Companies.Add(company);
        await setup.Context.SaveChangesAsync();
        var user = CreateUser(company.Id);
        var inactiveGroup = new Group
        {
            Name = "Archived",
            CompanyId = company.Id,
            IsActive = false
        };
        setup.Context.AddRange(user, inactiveGroup);
        await setup.Context.SaveChangesAsync();
        var service = new UserGroupService(setup.Context);

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.AssignUserGroupsAsync(
            user.Id, new AssignUserGroupsRequestDto { GroupIds = [inactiveGroup.Id] }));

        Assert.Empty(await setup.Context.UserGroups.ToListAsync());
    }

    [Fact]
    public async Task AssignUserGroupsAsync_AllowsClearingMembershipsForUserWithoutCompany()
    {
        await using var setup = await CreateContextAsync();
        var company = new Company { Name = "Acme" };
        setup.Context.Companies.Add(company);
        await setup.Context.SaveChangesAsync();

        var user = CreateUser(null);
        user.IsAdmin = true;
        user.SystemUser = false;
        var group = new Group { Name = "Legacy", CompanyId = company.Id };
        setup.Context.AddRange(user, group);
        await setup.Context.SaveChangesAsync();
        setup.Context.UserGroups.Add(new UserGroup
        {
            UserId = user.Id,
            GroupId = group.Id
        });
        await setup.Context.SaveChangesAsync();

        var service = new UserGroupService(setup.Context);
        var result = await service.AssignUserGroupsAsync(
            user.Id, new AssignUserGroupsRequestDto { GroupIds = [] });

        Assert.NotNull(result);
        Assert.Empty(result.Groups);
        Assert.Empty(await setup.Context.UserGroups.ToListAsync());
    }

    private static User CreateUser(int? companyId)
    {
        return new User
        {
            Name = "Test User",
            Email = "test@example.com",
            PasswordHash = "hash",
            PasswordExpiryDate = DateTime.UtcNow.AddMonths(2),
            CompanyId = companyId,
            IsAdmin = false,
            SystemUser = true
        };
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
