using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NeoArchiveAI.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class EnforceSingleActiveAdmin : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "UX_Users_OneActiveAdmin",
                table: "Users",
                column: "Role",
                unique: true,
                filter: "\"Role\" = 'ADMIN' AND \"Status\" = 1");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UX_Users_OneActiveAdmin",
                table: "Users");
        }
    }
}
