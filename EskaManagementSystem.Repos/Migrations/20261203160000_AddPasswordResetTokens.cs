using System;
using EskaManagementSystem.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EskaManagementSystem.Migrations;

[DbContext(typeof(AppDBContext))]
[Migration("20261203160000_AddPasswordResetTokens")]
public partial class AddPasswordResetTokens : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "CSR_PASSWORD_RESET_TOKENS",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                UserId = table.Column<int>(type: "int", nullable: false),
                CodeHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                ExpiryDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                Attempts = table.Column<int>(type: "int", nullable: false),
                IsUsed = table.Column<bool>(type: "bit", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CSR_PASSWORD_RESET_TOKENS", x => x.Id);
                table.ForeignKey(
                    name: "FK_CSR_PASSWORD_RESET_TOKENS_CSR_USERS_UserId",
                    column: x => x.UserId,
                    principalTable: "CSR_USERS",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_CSR_PASSWORD_RESET_TOKENS_UserId_CreatedAt",
            table: "CSR_PASSWORD_RESET_TOKENS",
            columns: new[] { "UserId", "CreatedAt" });
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "CSR_PASSWORD_RESET_TOKENS");
    }
}
