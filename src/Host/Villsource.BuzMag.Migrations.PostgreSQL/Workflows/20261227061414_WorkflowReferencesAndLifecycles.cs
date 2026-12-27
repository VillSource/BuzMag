using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Villsource.BuzMag.Migrations.PostgreSQL.Workflows
{
    /// <inheritdoc />
    public partial class WorkflowReferencesAndLifecycles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "BusinessRevision",
                schema: "workflows",
                table: "Tasks",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<string>(
                name: "ExecutionStatus",
                schema: "workflows",
                table: "Tasks",
                type: "text",
                nullable: false,
                defaultValue: "Starting");

            migrationBuilder.AddColumn<DateTime>(
                name: "FinishedAtUtc",
                schema: "workflows",
                table: "Tasks",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReferenceId",
                schema: "workflows",
                table: "Tasks",
                type: "character varying(11)",
                maxLength: 11,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "StartFailed",
                schema: "workflows",
                table: "Tasks",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "ClaimedByUserId",
                schema: "workflows",
                table: "TaskAssignments",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReferenceId",
                schema: "workflows",
                table: "TaskAssignments",
                type: "character varying(11)",
                maxLength: 11,
                nullable: true);

            // Keep existing IDs and foreign keys, including bindings in running Elsa instances.
            migrationBuilder.Sql("""
                DO $backfill$
                BEGIN
                    LOOP
                        WITH batch AS (
                            SELECT "Id" FROM workflows."Tasks"
                            WHERE "ReferenceId" IS NULL ORDER BY "Id" LIMIT 5000
                        )
                        UPDATE workflows."Tasks" AS target
                        SET "ReferenceId" = left(translate(encode(uuid_send(gen_random_uuid()), 'base64'), '+/', 'AZ'), 11)
                        FROM batch WHERE target."Id" = batch."Id";
                        EXIT WHEN NOT FOUND;
                    END LOOP;
                END
                $backfill$;
                ALTER TABLE workflows."Tasks" ALTER COLUMN "ReferenceId" SET NOT NULL;
                """);

            // Keep existing IDs and foreign keys, including bindings in running Elsa instances.
            migrationBuilder.Sql("""
                DO $backfill$
                BEGIN
                    LOOP
                        WITH batch AS (
                            SELECT "Id" FROM workflows."TaskAssignments"
                            WHERE "ReferenceId" IS NULL ORDER BY "Id" LIMIT 5000
                        )
                        UPDATE workflows."TaskAssignments" AS target
                        SET "ReferenceId" = left(translate(encode(uuid_send(gen_random_uuid()), 'base64'), '+/', 'AZ'), 11)
                        FROM batch WHERE target."Id" = batch."Id";
                        EXIT WHEN NOT FOUND;
                    END LOOP;
                END
                $backfill$;
                ALTER TABLE workflows."TaskAssignments" ALTER COLUMN "ReferenceId" SET NOT NULL;
                """);

            migrationBuilder.Sql("""
                UPDATE workflows."Tasks" SET "ExecutionStatus" = 'Cancelled', "FinishedAtUtc" = "CancelledAtUtc"
                WHERE "CancelledAtUtc" IS NOT NULL;

                UPDATE workflows."Tasks" AS d SET "StartFailed" = TRUE
                WHERE d."CancelledAtUtc" IS NULL AND EXISTS (
                    SELECT 1 FROM workflows."UserActionLogs" l
                    WHERE l."TenantId" = d."TenantId" AND l."TaskId" = d."Id" AND l."Kind" = 'StartFailed'
                );

                UPDATE workflows."TaskAssignments"
                SET "Status" = 'Superseded', "CancellationReason" = 'Workflow stopped waiting for this decision'
                WHERE "Status" = 'Pending' AND "ClosedAtUtc" IS NOT NULL;

                DO $inbox$
                BEGIN
                    IF to_regclass('notifications."Notifications"') IS NOT NULL THEN
                        UPDATE notifications."Notifications" n
                        SET "MetadataJson" = (n."MetadataJson" - 'taskId' - 'assignmentId') ||
                            jsonb_build_object('taskRefId', d."ReferenceId", 'assignmentRefId', a."ReferenceId")
                        FROM workflows."TaskAssignments" a JOIN workflows."Tasks" d
                            ON d."Id" = a."DocumentTaskId" AND d."TenantId" = a."TenantId"
                        WHERE n."Type" = 'workflow.task' AND n."TenantId" = a."TenantId" AND n."Id" = a."Id";
                    END IF;
                END
                $inbox$;
                """);

            migrationBuilder.CreateTable(
                name: "StatusDeliveries",
                schema: "workflows",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    InstanceId = table.Column<string>(type: "text", nullable: false),
                    Consumer = table.Column<string>(type: "text", nullable: false),
                    EventId = table.Column<Guid>(type: "uuid", nullable: false),
                    Revision = table.Column<long>(type: "bigint", nullable: false),
                    TenantId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StatusDeliveries", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Tasks_ReferenceId",
                schema: "workflows",
                table: "Tasks",
                columns: new[] { "ReferenceId", "TenantId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TaskAssignments_ReferenceId",
                schema: "workflows",
                table: "TaskAssignments",
                columns: new[] { "ReferenceId", "TenantId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StatusDeliveries_TenantId_EventId_Consumer",
                schema: "workflows",
                table: "StatusDeliveries",
                columns: new[] { "TenantId", "EventId", "Consumer" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StatusDeliveries_TenantId_InstanceId_Consumer_Revision",
                schema: "workflows",
                table: "StatusDeliveries",
                columns: new[] { "TenantId", "InstanceId", "Consumer", "Revision" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $inbox$
                BEGIN
                    IF to_regclass('notifications."Notifications"') IS NOT NULL THEN
                        UPDATE notifications."Notifications" n
                        SET "MetadataJson" = (n."MetadataJson" - 'taskRefId' - 'assignmentRefId') ||
                            jsonb_build_object('taskId', a."DocumentTaskId", 'assignmentId', a."Id")
                        FROM workflows."TaskAssignments" a
                        WHERE n."Type" = 'workflow.task' AND n."TenantId" = a."TenantId"
                            AND n."MetadataJson"->>'assignmentRefId' = a."ReferenceId";
                    END IF;
                END
                $inbox$;
                UPDATE workflows."TaskAssignments" SET "Status" = 'Pending', "CancellationReason" = NULL
                WHERE "Status" = 'Superseded';
                """);

            migrationBuilder.DropTable(
                name: "StatusDeliveries",
                schema: "workflows");

            migrationBuilder.DropIndex(
                name: "IX_Tasks_ReferenceId",
                schema: "workflows",
                table: "Tasks");

            migrationBuilder.DropIndex(
                name: "IX_TaskAssignments_ReferenceId",
                schema: "workflows",
                table: "TaskAssignments");

            migrationBuilder.DropColumn(
                name: "BusinessRevision",
                schema: "workflows",
                table: "Tasks");

            migrationBuilder.DropColumn(
                name: "ExecutionStatus",
                schema: "workflows",
                table: "Tasks");

            migrationBuilder.DropColumn(
                name: "FinishedAtUtc",
                schema: "workflows",
                table: "Tasks");

            migrationBuilder.DropColumn(
                name: "ReferenceId",
                schema: "workflows",
                table: "Tasks");

            migrationBuilder.DropColumn(
                name: "StartFailed",
                schema: "workflows",
                table: "Tasks");

            migrationBuilder.DropColumn(
                name: "ClaimedByUserId",
                schema: "workflows",
                table: "TaskAssignments");

            migrationBuilder.DropColumn(
                name: "ReferenceId",
                schema: "workflows",
                table: "TaskAssignments");
        }
    }
}
