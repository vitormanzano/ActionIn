using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ActionIn.Authentication.Data.Migrations
{
    /// <inheritdoc />
    public partial class MoveToAuthenticationSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropPrimaryKey(
                name: "PK_Accounts",
                table: "Accounts");

            migrationBuilder.EnsureSchema(
                name: "authentication");

            migrationBuilder.RenameTable(
                name: "Accounts",
                newName: "accounts",
                newSchema: "authentication");

            migrationBuilder.RenameColumn(
                name: "Id",
                schema: "authentication",
                table: "accounts",
                newName: "id");

            migrationBuilder.RenameIndex(
                name: "IX_Accounts_username",
                schema: "authentication",
                table: "accounts",
                newName: "ix_accounts_username");

            migrationBuilder.RenameIndex(
                name: "IX_Accounts_email",
                schema: "authentication",
                table: "accounts",
                newName: "ix_accounts_email");

            migrationBuilder.AddPrimaryKey(
                name: "PK_accounts",
                schema: "authentication",
                table: "accounts",
                column: "id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropPrimaryKey(
                name: "PK_accounts",
                schema: "authentication",
                table: "accounts");

            migrationBuilder.RenameTable(
                name: "accounts",
                schema: "authentication",
                newName: "Accounts",
                newSchema: "public");

            migrationBuilder.RenameColumn(
                name: "id",
                table: "Accounts",
                newName: "Id");

            migrationBuilder.RenameIndex(
                name: "ix_accounts_username",
                table: "Accounts",
                newName: "IX_Accounts_username");

            migrationBuilder.RenameIndex(
                name: "ix_accounts_email",
                table: "Accounts",
                newName: "IX_Accounts_email");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Accounts",
                table: "Accounts",
                column: "Id");
        }
    }
}
