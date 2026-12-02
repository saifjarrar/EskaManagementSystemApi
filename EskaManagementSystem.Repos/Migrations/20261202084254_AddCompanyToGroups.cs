using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EskaManagementSystem.Migrations
{
    /// <inheritdoc />
    public partial class AddCompanyToGroups : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "CompanyId",
                table: "CSR_GROUPS",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_CSR_GROUPS_CompanyId",
                table: "CSR_GROUPS",
                column: "CompanyId");

            migrationBuilder.AddForeignKey(
                name: "FK_CSR_GROUPS_CRG_COMPANIES_CompanyId",
                table: "CSR_GROUPS",
                column: "CompanyId",
                principalTable: "CRG_COMPANIES",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CSR_GROUPS_CRG_COMPANIES_CompanyId",
                table: "CSR_GROUPS");

            migrationBuilder.DropIndex(
                name: "IX_CSR_GROUPS_CompanyId",
                table: "CSR_GROUPS");

            migrationBuilder.DropColumn(
                name: "CompanyId",
                table: "CSR_GROUPS");
        }
    }
}
