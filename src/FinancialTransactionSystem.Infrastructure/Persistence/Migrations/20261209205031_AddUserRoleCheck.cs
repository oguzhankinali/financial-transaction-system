using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FinancialTransactionSystem.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddUserRoleCheck : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddCheckConstraint(
                name: "CK_Users_Role",
                table: "Users",
                sql: "\"Role\" IN ('Operator', 'Viewer')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Users_Role",
                table: "Users");
        }
    }
}
