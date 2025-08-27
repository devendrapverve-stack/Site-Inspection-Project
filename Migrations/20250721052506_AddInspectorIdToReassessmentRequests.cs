using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SiteInspectionManagement11.Migrations
{
    /// <inheritdoc />
    public partial class AddInspectorIdToReassessmentRequests : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "InspectorId",
                table: "ReassessmentRequests",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ReassessmentRequests_InspectorId",
                table: "ReassessmentRequests",
                column: "InspectorId");

            migrationBuilder.AddForeignKey(
                name: "FK_ReassessmentRequests_Users_InspectorId",
                table: "ReassessmentRequests",
                column: "InspectorId",
                principalTable: "Users",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ReassessmentRequests_Users_InspectorId",
                table: "ReassessmentRequests");

            migrationBuilder.DropIndex(
                name: "IX_ReassessmentRequests_InspectorId",
                table: "ReassessmentRequests");

            migrationBuilder.DropColumn(
                name: "InspectorId",
                table: "ReassessmentRequests");
        }
    }
}
