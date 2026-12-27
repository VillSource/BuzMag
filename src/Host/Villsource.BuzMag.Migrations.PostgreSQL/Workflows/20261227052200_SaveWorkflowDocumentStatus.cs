using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Villsource.BuzMag.Migrations.PostgreSQL.Workflows
{
    /// <inheritdoc />
    public partial class SaveWorkflowDocumentStatus : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Status",
                schema: "workflows",
                table: "Tasks",
                type: "text",
                nullable: true);

            // Only confirmed forced cancellations have a known historical workflow status.
            migrationBuilder.Sql("""
                UPDATE workflows."Tasks" SET "Status" = 'Cancelled'
                WHERE "CancelledAtUtc" IS NOT NULL AND "CancellationReason" = 'Workflow cancelled by request';
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Status",
                schema: "workflows",
                table: "Tasks");
        }
    }
}
