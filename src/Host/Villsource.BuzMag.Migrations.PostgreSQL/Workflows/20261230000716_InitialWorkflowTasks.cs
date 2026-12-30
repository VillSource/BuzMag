using System;
using System.Text.Json;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Villsource.BuzMag.Migrations.PostgreSQL.Workflows
{
    /// <inheritdoc />
    public partial class InitialWorkflowTasks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "workflows");

            migrationBuilder.CreateTable(
                name: "WorkflowTasks",
                schema: "workflows",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ReferenceId = table.Column<string>(type: "character varying(11)", maxLength: 11, nullable: false),
                    WorkflowDefinitionId = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    WorkflowVersion = table.Column<int>(type: "integer", nullable: false),
                    WorkflowInstanceId = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    CorrelationId = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    SourceName = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    ObjectType = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    ContextJson = table.Column<JsonDocument>(type: "jsonb", nullable: true),
                    Status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    StartedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedOnUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModifiedOnUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedOnUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    DeletedBy = table.Column<string>(type: "text", nullable: true),
                    TenantId = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkflowTasks", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_WorkflowTasks_CorrelationId",
                schema: "workflows",
                table: "WorkflowTasks",
                column: "CorrelationId");

            migrationBuilder.CreateIndex(
                name: "IX_WorkflowTasks_ReferenceId",
                schema: "workflows",
                table: "WorkflowTasks",
                columns: new[] { "ReferenceId", "TenantId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WorkflowTasks_SourceName_ObjectType",
                schema: "workflows",
                table: "WorkflowTasks",
                columns: new[] { "SourceName", "ObjectType" });

            migrationBuilder.CreateIndex(
                name: "IX_WorkflowTasks_StartedAtUtc",
                schema: "workflows",
                table: "WorkflowTasks",
                column: "StartedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_WorkflowTasks_Status",
                schema: "workflows",
                table: "WorkflowTasks",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_WorkflowTasks_WorkflowDefinitionId",
                schema: "workflows",
                table: "WorkflowTasks",
                column: "WorkflowDefinitionId");

            migrationBuilder.CreateIndex(
                name: "IX_WorkflowTasks_WorkflowInstanceId",
                schema: "workflows",
                table: "WorkflowTasks",
                columns: new[] { "WorkflowInstanceId", "TenantId" },
                unique: true,
                filter: "\"IsDeleted\" = FALSE");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "WorkflowTasks",
                schema: "workflows");
        }
    }
}
