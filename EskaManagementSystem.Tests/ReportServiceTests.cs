using EskaManagementSystem.Data;
using EskaManagementSystem.Models;
using EskaManagementSystem.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace EskaManagementSystem.Tests;

public class ReportServiceTests
{
    [Fact]
    public async Task GetUsersGroupsReportAsync_ReturnsUsersAndAssignedGroups()
    {
        await using var setup = await CreateContextAsync();
        var company = new Company { Name = "Acme" };
        setup.Context.Companies.Add(company);
        await setup.Context.SaveChangesAsync();
        var user = CreateUser("Jane Doe", "jane@example.com", company.Id);
        var group = new Group { Name = "Support", CompanyId = company.Id };
        setup.Context.AddRange(user, group);
        await setup.Context.SaveChangesAsync();
        setup.Context.UserGroups.Add(new UserGroup { UserId = user.Id, GroupId = group.Id });
        await setup.Context.SaveChangesAsync();
        var service = new ReportService(setup.Context);

        var result = await service.GetUsersGroupsReportAsync(null, null);

        var row = Assert.Single(result);
        Assert.Equal("Jane Doe", row.UserName);
        Assert.Equal("Acme", row.CompanyName);
        Assert.Equal(new[] { "Support" }, row.GroupNames);
    }

    [Fact]
    public async Task GetUsersGroupsReportAsync_FiltersByCompanyAndSearchTerm()
    {
        await using var setup = await CreateContextAsync();
        var acme = new Company { Name = "Acme" };
        var globex = new Company { Name = "Globex" };
        setup.Context.AddRange(acme, globex);
        await setup.Context.SaveChangesAsync();
        setup.Context.AddRange(
            CreateUser("Jane Doe", "jane@example.com", acme.Id),
            CreateUser("John Smith", "john@example.com", globex.Id));
        await setup.Context.SaveChangesAsync();
        var service = new ReportService(setup.Context);

        var byCompany = await service.GetUsersGroupsReportAsync(acme.Id, null);
        var bySearch = await service.GetUsersGroupsReportAsync(null, "john");

        Assert.Single(byCompany);
        Assert.Equal("Jane Doe", byCompany[0].UserName);
        Assert.Single(bySearch);
        Assert.Equal("John Smith", bySearch[0].UserName);
    }

    private static User CreateUser(string name, string email, int companyId)
    {
        return new User
        {
            Name = name,
            Email = email,
            PasswordHash = "test-hash",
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
