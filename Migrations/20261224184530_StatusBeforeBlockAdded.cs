using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TheApp.Migrations
{
    /// <inheritdoc />
    public partial class StatusBeforeBlockAdded : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Users_Statuses_StatusId",
                table: "Users");

            migrationBuilder.DropIndex(
                name: "IX_Users_StatusId",
                table: "Users");

            migrationBuilder.AddColumn<int>(
                name: "StatusBeforeBlockId",
                table: "Users",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Users_StatusBeforeBlockId",
                table: "Users",
                column: "StatusBeforeBlockId");

            migrationBuilder.AddForeignKey(
                name: "FK_Users_Statuses_StatusBeforeBlockId",
                table: "Users",
                column: "StatusBeforeBlockId",
                principalTable: "Statuses",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Users_Statuses_StatusBeforeBlockId",
                table: "Users");

            migrationBuilder.DropIndex(
                name: "IX_Users_StatusBeforeBlockId",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "StatusBeforeBlockId",
                table: "Users");

            migrationBuilder.CreateIndex(
                name: "IX_Users_StatusId",
                table: "Users",
                column: "StatusId");

            migrationBuilder.AddForeignKey(
                name: "FK_Users_Statuses_StatusId",
                table: "Users",
                column: "StatusId",
                principalTable: "Statuses",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
