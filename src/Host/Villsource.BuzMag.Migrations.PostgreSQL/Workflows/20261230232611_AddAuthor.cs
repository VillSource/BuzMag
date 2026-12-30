using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Villsource.BuzMag.Migrations.PostgreSQL.Workflows
{
    /// <inheritdoc />
    public partial class AddAuthor : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Anchor",
                schema: "workflows",
                table: "WorkflowTasks",
                type: "character varying(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Initiator",
                schema: "workflows",
                table: "WorkflowTasks",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_WorkflowTasks_Anchor",
                schema: "workflows",
                table: "WorkflowTasks",
                column: "Anchor");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_WorkflowTasks_Anchor",
                schema: "workflows",
                table: "WorkflowTasks");

            migrationBuilder.DropColumn(
                name: "Anchor",
                schema: "workflows",
                table: "WorkflowTasks");

            migrationBuilder.DropColumn(
                name: "Initiator",
                schema: "workflows",
                table: "WorkflowTasks");
        }
    }
}
