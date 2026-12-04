using EskaManagementSystem.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EskaManagementSystem.Migrations;

[DbContext(typeof(AppDBContext))]
[Migration("20261204120000_AddCompanyAndGroupUniqueIndexes")]
public partial class AddCompanyAndGroupUniqueIndexes : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(
            """
            IF EXISTS (
                SELECT 1
                FROM [CRG_COMPANIES]
                GROUP BY [Name]
                HAVING COUNT(*) > 1
            )
            BEGIN
                THROW 51000, 'Cannot add the unique company-name index because duplicate company names exist. Resolve duplicates and retry the migration.', 1;
            END;

            IF EXISTS (
                SELECT 1
                FROM [CSR_GROUPS]
                GROUP BY [CompanyId], [Name]
                HAVING COUNT(*) > 1
            )
            BEGIN
                THROW 51001, 'Cannot add the unique group-name index because duplicate group names exist within a company. Resolve duplicates and retry the migration.', 1;
            END;
            """);

        migrationBuilder.CreateIndex(
            name: "IX_CRG_COMPANIES_Name",
            table: "CRG_COMPANIES",
            column: "Name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_CSR_GROUPS_CompanyId_Name",
            table: "CSR_GROUPS",
            columns: new[] { "CompanyId", "Name" },
            unique: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_CRG_COMPANIES_Name",
            table: "CRG_COMPANIES");

        migrationBuilder.DropIndex(
            name: "IX_CSR_GROUPS_CompanyId_Name",
            table: "CSR_GROUPS");
    }
}
