using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Villsource.BuzMag.Migrations.PostgreSQL.Workflows;

public partial class TrackWorkflowDocuments : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // Preserve original assignment IDs referenced by live Elsa bookmarks, logs and notifications.
        migrationBuilder.Sql("""
            ALTER TABLE workflows."Tasks" RENAME TO "TaskAssignments";
            ALTER TABLE workflows."TaskAssignments" RENAME CONSTRAINT "PK_Tasks" TO "PK_TaskAssignments";
            ALTER INDEX workflows."IX_Tasks_TenantId_AssigneeUserId_Status_CreatedAtUtc" RENAME TO "IX_TaskAssignments_TenantId_AssigneeUserId_Status_CreatedAtUtc";
            ALTER INDEX workflows."IX_Tasks_TenantId_InitiatorUserId_CreatedAtUtc" RENAME TO "IX_TaskAssignments_TenantId_InitiatorUserId_CreatedAtUtc";
            ALTER INDEX workflows."IX_Tasks_TenantId_InstanceId_ActivityExecutionId" RENAME TO "IX_TaskAssignments_TenantId_InstanceId_ActivityExecutionId";
            ALTER INDEX workflows."IX_Tasks_TenantId_OwnerUserId_CreatedAtUtc" RENAME TO "IX_TaskAssignments_TenantId_OwnerUserId_CreatedAtUtc";
            ALTER INDEX workflows."IX_Tasks_TenantId_SourceName_ObjectType_DocumentId" RENAME TO "IX_TaskAssignments_TenantId_SourceName_ObjectType_DocumentId";
            ALTER INDEX workflows."IX_Tasks_TenantId_Status_Id" RENAME TO "IX_TaskAssignments_TenantId_Status_Id";

            CREATE TABLE workflows."Tasks" (
                "Id" uuid CONSTRAINT "PK_Tasks" PRIMARY KEY,
                "TenantId" varchar(64) NOT NULL,
                "InstanceId" text NOT NULL, "DefinitionId" text NOT NULL, "WorkflowVersion" integer NOT NULL,
                "CorrelationId" text NOT NULL, "SourceName" text NOT NULL, "ObjectType" text NOT NULL,
                "OwnerUserId" uuid NOT NULL, "InitiatorUserId" uuid NOT NULL, "AssigneeUserId" uuid,
                "DocumentId" text NOT NULL, "DocumentNumber" text, "Title" text NOT NULL,
                "SourceUrl" text, "DocumentSnapshot" jsonb, "Message" text,
                "CreatedAtUtc" timestamptz NOT NULL, "CancelledAtUtc" timestamptz, "CancellationReason" text
            );
            CREATE UNIQUE INDEX "UX_Tasks_Document" ON workflows."Tasks" ("TenantId", "OwnerUserId", "InitiatorUserId", "CorrelationId", "SourceName", "ObjectType");
            CREATE INDEX "IX_Tasks_TenantId_InstanceId" ON workflows."Tasks" ("TenantId", "InstanceId");
            CREATE INDEX "IX_Tasks_TenantId_InitiatorUserId_CreatedAtUtc" ON workflows."Tasks" ("TenantId", "InitiatorUserId", "CreatedAtUtc");

            INSERT INTO workflows."Tasks" ("Id", "CreatedAtUtc", "TenantId", "OwnerUserId", "InitiatorUserId", "CorrelationId", "SourceName", "ObjectType", "InstanceId", "DefinitionId", "WorkflowVersion", "DocumentId",
                "DocumentNumber", "Title", "SourceUrl", "DocumentSnapshot", "Message", "AssigneeUserId")
            SELECT gen_random_uuid(), first_seen, "TenantId", "OwnerUserId", "InitiatorUserId", "CorrelationId", "SourceName", "ObjectType", "InstanceId", "DefinitionId", "WorkflowVersion", "DocumentId",
                "DocumentNumber", "Title", "SourceUrl", "DocumentSnapshot", "Message", "AssigneeUserId"
            FROM (
                SELECT DISTINCT ON ("TenantId", "OwnerUserId", "InitiatorUserId", "CorrelationId", "SourceName", "ObjectType") *,
                    min("CreatedAtUtc") OVER (PARTITION BY "TenantId", "OwnerUserId", "InitiatorUserId", "CorrelationId", "SourceName", "ObjectType") AS first_seen
                FROM workflows."TaskAssignments"
                ORDER BY "TenantId", "OwnerUserId", "InitiatorUserId", "CorrelationId", "SourceName", "ObjectType", "CreatedAtUtc" DESC, "Id" DESC
            ) latest;

            ALTER TABLE workflows."TaskAssignments" ADD COLUMN "DocumentTaskId" uuid;
            UPDATE workflows."TaskAssignments" a SET "DocumentTaskId" = d."Id"
            FROM workflows."Tasks" d
            WHERE a."TenantId" = d."TenantId"
              AND a."OwnerUserId" = d."OwnerUserId"
              AND a."InitiatorUserId" = d."InitiatorUserId"
              AND a."CorrelationId" = d."CorrelationId"
              AND a."SourceName" = d."SourceName"
              AND a."ObjectType" = d."ObjectType";
            ALTER TABLE workflows."TaskAssignments" ALTER COLUMN "DocumentTaskId" SET NOT NULL,
                ADD CONSTRAINT "FK_TaskAssignments_Tasks_DocumentTaskId" FOREIGN KEY ("DocumentTaskId")
                REFERENCES workflows."Tasks" ("Id") ON DELETE RESTRICT;
            CREATE INDEX "IX_TaskAssignments_DocumentTaskId" ON workflows."TaskAssignments" ("DocumentTaskId");
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            ALTER TABLE workflows."TaskAssignments" DROP COLUMN "DocumentTaskId";
            DROP TABLE workflows."Tasks";
            ALTER TABLE workflows."TaskAssignments" RENAME TO "Tasks";
            ALTER TABLE workflows."Tasks" RENAME CONSTRAINT "PK_TaskAssignments" TO "PK_Tasks";
            ALTER INDEX workflows."IX_TaskAssignments_TenantId_AssigneeUserId_Status_CreatedAtUtc" RENAME TO "IX_Tasks_TenantId_AssigneeUserId_Status_CreatedAtUtc";
            ALTER INDEX workflows."IX_TaskAssignments_TenantId_InitiatorUserId_CreatedAtUtc" RENAME TO "IX_Tasks_TenantId_InitiatorUserId_CreatedAtUtc";
            ALTER INDEX workflows."IX_TaskAssignments_TenantId_InstanceId_ActivityExecutionId" RENAME TO "IX_Tasks_TenantId_InstanceId_ActivityExecutionId";
            ALTER INDEX workflows."IX_TaskAssignments_TenantId_OwnerUserId_CreatedAtUtc" RENAME TO "IX_Tasks_TenantId_OwnerUserId_CreatedAtUtc";
            ALTER INDEX workflows."IX_TaskAssignments_TenantId_SourceName_ObjectType_DocumentId" RENAME TO "IX_Tasks_TenantId_SourceName_ObjectType_DocumentId";
            ALTER INDEX workflows."IX_TaskAssignments_TenantId_Status_Id" RENAME TO "IX_Tasks_TenantId_Status_Id";
            """);
    }
}
