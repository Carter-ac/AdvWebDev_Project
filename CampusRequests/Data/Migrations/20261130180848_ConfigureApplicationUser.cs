using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CampusRequests.Data.Migrations
{
    /// <inheritdoc />
    public partial class ConfigureApplicationUser : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Notes_MaintenanceRequests_MaintenanceRequestId1",
                table: "Notes");

            migrationBuilder.DropIndex(
                name: "IX_Notes_MaintenanceRequestId1",
                table: "Notes");

            migrationBuilder.DropColumn(
                name: "MaintenanceRequestId1",
                table: "Notes");

            migrationBuilder.AddColumn<int>(
                name: "Priority",
                table: "MaintenanceRequests",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Priority",
                table: "MaintenanceRequests");

            migrationBuilder.AddColumn<int>(
                name: "MaintenanceRequestId1",
                table: "Notes",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Notes_MaintenanceRequestId1",
                table: "Notes",
                column: "MaintenanceRequestId1");

            migrationBuilder.AddForeignKey(
                name: "FK_Notes_MaintenanceRequests_MaintenanceRequestId1",
                table: "Notes",
                column: "MaintenanceRequestId1",
                principalTable: "MaintenanceRequests",
                principalColumn: "Id");
        }
    }
}
