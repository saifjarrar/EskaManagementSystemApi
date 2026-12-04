using EskaManagementSystem.Models;
using Microsoft.EntityFrameworkCore;

namespace EskaManagementSystem.Data;

public class AppDBContext : DbContext
{
    public AppDBContext(DbContextOptions<AppDBContext> options)
        : base(options)
    {
    }

    public DbSet<Company> Companies { get; set; }
    public DbSet<User> Users { get; set; }
    public DbSet<Group> Groups { get; set; }
    public DbSet<UserGroup> UserGroups { get; set; }
    public DbSet<PasswordResetToken> PasswordResetTokens { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        ConfigureCompanyRelationship(modelBuilder);
        ConfigureCompanyIndexes(modelBuilder);
        ConfigureGroupRelationship(modelBuilder);
        ConfigureGroupIndexes(modelBuilder);
        ConfigureUserIndexes(modelBuilder);
        ConfigureUserGroupRelationship(modelBuilder);
        ConfigurePasswordResetTokenRelationship(modelBuilder);
       
    }

    private static void ConfigurePasswordResetTokenRelationship(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<PasswordResetToken>()
            .HasOne(token => token.User)
            .WithMany()
            .HasForeignKey(token => token.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<PasswordResetToken>()
            .HasIndex(token => new { token.UserId, token.CreatedAt });
    }

    private static void ConfigureCompanyRelationship(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>()
            .HasOne(user => user.Company)
            .WithMany(company => company.Users)
            .HasForeignKey(user => user.CompanyId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);
    }

    private static void ConfigureCompanyIndexes(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Company>()
            .HasIndex(company => company.Name)
            .IsUnique();
    }

    private static void ConfigureGroupIndexes(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Group>()
            .HasIndex(group => new { group.CompanyId, group.Name })
            .IsUnique();
    }

    private static void ConfigureUserIndexes(ModelBuilder modelBuilder)
    {
        var userEntity = modelBuilder.Entity<User>();

        userEntity
            .HasIndex(user => user.Email)
            .IsUnique();

        userEntity
            .HasIndex(user => new { user.CompanyId, user.Name })
            .IsUnique()
            .HasFilter("[CompanyId] IS NOT NULL");

        userEntity
            .HasIndex(user => user.Name)
            .IsUnique()
            .HasFilter("[CompanyId] IS NULL");
    }

    private static void ConfigureUserGroupRelationship(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<UserGroup>()
            .HasKey(userGroup => new
            {
                userGroup.UserId,
                userGroup.GroupId
            });

        modelBuilder.Entity<UserGroup>()
            .HasOne(userGroup => userGroup.User)
            .WithMany(user => user.UserGroups)
            .HasForeignKey(userGroup => userGroup.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<UserGroup>()
            .HasOne(userGroup => userGroup.Group)
            .WithMany(group => group.UserGroups)
            .HasForeignKey(userGroup => userGroup.GroupId)
            .OnDelete(DeleteBehavior.Restrict);
    }
    private static void ConfigureGroupRelationship(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Group>()
            .HasOne(group => group.Company)
            .WithMany(company => company.Groups)
            .HasForeignKey(group => group.CompanyId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);
    }
}