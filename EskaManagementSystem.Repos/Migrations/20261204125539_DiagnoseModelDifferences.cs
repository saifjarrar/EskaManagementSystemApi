using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EskaManagementSystem.Migrations
{
    /// <inheritdoc />
    public partial class DiagnoseModelDifferences : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_CSR_GROUPS_CompanyId",
                table: "CSR_GROUPS");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_CSR_GROUPS_CompanyId",
                table: "CSR_GROUPS",
                column: "CompanyId");
        }
    }
}
