using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FlowDesk.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReportingIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Requests_CreatedAt",
                table: "Requests");

            migrationBuilder.DropIndex(
                name: "IX_Approvals_ActorId",
                table: "Approvals");

            migrationBuilder.CreateIndex(
                name: "IX_Requests_CreatedAt_Number",
                table: "Requests",
                columns: new[] { "CreatedAt", "Number" })
                .Annotation("SqlServer:Include", new[] { "Status", "DueAt", "TypeId" });

            migrationBuilder.CreateIndex(
                name: "IX_Requests_CurrentStepSequence",
                table: "Requests",
                column: "CurrentStepSequence",
                filter: "[CurrentStepSequence] IS NOT NULL")
                .Annotation("SqlServer:Include", new[] { "VersionId", "RequesterId" });

            migrationBuilder.CreateIndex(
                name: "IX_Approvals_ActorId_RequestId",
                table: "Approvals",
                columns: new[] { "ActorId", "RequestId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Requests_CreatedAt_Number",
                table: "Requests");

            migrationBuilder.DropIndex(
                name: "IX_Requests_CurrentStepSequence",
                table: "Requests");

            migrationBuilder.DropIndex(
                name: "IX_Approvals_ActorId_RequestId",
                table: "Approvals");

            migrationBuilder.CreateIndex(
                name: "IX_Requests_CreatedAt",
                table: "Requests",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_Approvals_ActorId",
                table: "Approvals",
                column: "ActorId");
        }
    }
}
