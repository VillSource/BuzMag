using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Villsource.BuzMag.Migrations.PostgreSQL.Workflows
{
    /// <inheritdoc />
    public partial class AddWorkflowTasksAndUserActions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "workflows");

            migrationBuilder.CreateTable(
                name: "Tasks",
                schema: "workflows",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    InstanceId = table.Column<string>(type: "text", nullable: false),
                    ActivityExecutionId = table.Column<string>(type: "text", nullable: false),
                    DefinitionId = table.Column<string>(type: "text", nullable: false),
                    WorkflowVersion = table.Column<int>(type: "integer", nullable: false),
                    CorrelationId = table.Column<string>(type: "text", nullable: false),
                    SourceName = table.Column<string>(type: "text", nullable: false),
                    ObjectType = table.Column<string>(type: "text", nullable: false),
                    DocumentId = table.Column<string>(type: "text", nullable: false),
                    DocumentNumber = table.Column<string>(type: "text", nullable: true),
                    Title = table.Column<string>(type: "text", nullable: false),
                    SourceUrl = table.Column<string>(type: "text", nullable: true),
                    DocumentSnapshot = table.Column<string>(type: "jsonb", nullable: true),
                    Message = table.Column<string>(type: "text", nullable: true),
                    OwnerUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    InitiatorUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssigneeUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Status = table.Column<string>(type: "text", nullable: false),
                    ReadyAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    NotifiedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ClosedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CompletedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ActionTaken = table.Column<string>(type: "text", nullable: true),
                    CancellationReason = table.Column<string>(type: "text", nullable: true),
                    AttemptId = table.Column<Guid>(type: "uuid", nullable: true),
                    ClaimedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ClaimedAction = table.Column<string>(type: "text", nullable: true),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    TenantId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Tasks", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "UserActionLogs",
                schema: "workflows",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OccurredAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    AttemptId = table.Column<Guid>(type: "uuid", nullable: true),
                    ActorId = table.Column<Guid>(type: "uuid", nullable: true),
                    Kind = table.Column<string>(type: "text", nullable: false),
                    InstanceId = table.Column<string>(type: "text", nullable: true),
                    TaskId = table.Column<Guid>(type: "uuid", nullable: true),
                    Action = table.Column<string>(type: "text", nullable: true),
                    EventName = table.Column<string>(type: "text", nullable: true),
                    Reason = table.Column<string>(type: "text", nullable: true),
                    CorrelationId = table.Column<string>(type: "text", nullable: true),
                    TenantId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserActionLogs", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Tasks_TenantId_AssigneeUserId_Status_CreatedAtUtc",
                schema: "workflows",
                table: "Tasks",
                columns: new[] { "TenantId", "AssigneeUserId", "Status", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_Tasks_TenantId_InitiatorUserId_CreatedAtUtc",
                schema: "workflows",
                table: "Tasks",
                columns: new[] { "TenantId", "InitiatorUserId", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_Tasks_TenantId_InstanceId_ActivityExecutionId",
                schema: "workflows",
                table: "Tasks",
                columns: new[] { "TenantId", "InstanceId", "ActivityExecutionId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Tasks_TenantId_OwnerUserId_CreatedAtUtc",
                schema: "workflows",
                table: "Tasks",
                columns: new[] { "TenantId", "OwnerUserId", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_Tasks_TenantId_SourceName_ObjectType_DocumentId",
                schema: "workflows",
                table: "Tasks",
                columns: new[] { "TenantId", "SourceName", "ObjectType", "DocumentId" });

            migrationBuilder.CreateIndex(
                name: "IX_Tasks_TenantId_Status_Id",
                schema: "workflows",
                table: "Tasks",
                columns: new[] { "TenantId", "Status", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_UserActionLogs_TenantId_ActorId_OccurredAtUtc",
                schema: "workflows",
                table: "UserActionLogs",
                columns: new[] { "TenantId", "ActorId", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_UserActionLogs_TenantId_AttemptId",
                schema: "workflows",
                table: "UserActionLogs",
                columns: new[] { "TenantId", "AttemptId" });

            migrationBuilder.CreateIndex(
                name: "IX_UserActionLogs_TenantId_InstanceId_OccurredAtUtc",
                schema: "workflows",
                table: "UserActionLogs",
                columns: new[] { "TenantId", "InstanceId", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_UserActionLogs_TenantId_TaskId_OccurredAtUtc",
                schema: "workflows",
                table: "UserActionLogs",
                columns: new[] { "TenantId", "TaskId", "OccurredAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Tasks",
                schema: "workflows");

            migrationBuilder.DropTable(
                name: "UserActionLogs",
                schema: "workflows");
        }
    }
}
