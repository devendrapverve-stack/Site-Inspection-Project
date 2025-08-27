using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SiteInspectionManagement11.Migrations
{
    /// <inheritdoc />
    public partial class AddClientToReassessmentRequest : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ClientId",
                table: "ReassessmentRequests",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ReassessmentRequests_ClientId",
                table: "ReassessmentRequests",
                column: "ClientId");

            migrationBuilder.AddForeignKey(
                name: "FK_ReassessmentRequests_Users_ClientId",
                table: "ReassessmentRequests",
                column: "ClientId",
                principalTable: "Users",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ReassessmentRequests_Users_ClientId",
                table: "ReassessmentRequests");

            migrationBuilder.DropIndex(
                name: "IX_ReassessmentRequests_ClientId",
                table: "ReassessmentRequests");

            migrationBuilder.DropColumn(
                name: "ClientId",
                table: "ReassessmentRequests");
        }
    }
}
