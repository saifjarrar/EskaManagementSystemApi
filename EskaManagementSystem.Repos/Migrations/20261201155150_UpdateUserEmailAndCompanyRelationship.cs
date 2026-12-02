using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EskaManagementSystem.Migrations
{
    /// <inheritdoc />
    public partial class UpdateUserEmailAndCompanyRelationship : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_CSR_USERS_CompanyId_Username",
                table: "CSR_USERS");

            migrationBuilder.DropColumn(
                name: "Username",
                table: "CSR_USERS");

            migrationBuilder.AlterColumn<string>(
                name: "PhoneNumber",
                table: "CSR_USERS",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(20)",
                oldMaxLength: 20);

            migrationBuilder.AlterColumn<int>(
                name: "CompanyId",
                table: "CSR_USERS",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.CreateIndex(
                name: "IX_CSR_USERS_CompanyId_Name",
                table: "CSR_USERS",
                columns: new[] { "CompanyId", "Name" },
                unique: true,
                filter: "[CompanyId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_CSR_USERS_Email",
                table: "CSR_USERS",
                column: "Email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CSR_USERS_Name",
                table: "CSR_USERS",
                column: "Name",
                unique: true,
                filter: "[CompanyId] IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_CSR_USERS_CompanyId_Name",
                table: "CSR_USERS");

            migrationBuilder.DropIndex(
                name: "IX_CSR_USERS_Email",
                table: "CSR_USERS");

            migrationBuilder.DropIndex(
                name: "IX_CSR_USERS_Name",
                table: "CSR_USERS");

            migrationBuilder.AlterColumn<string>(
                name: "PhoneNumber",
                table: "CSR_USERS",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(20)",
                oldMaxLength: 20,
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "CompanyId",
                table: "CSR_USERS",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Username",
                table: "CSR_USERS",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "IX_CSR_USERS_CompanyId_Username",
                table: "CSR_USERS",
                columns: new[] { "CompanyId", "Username" },
                unique: true);
        }
    }
}
