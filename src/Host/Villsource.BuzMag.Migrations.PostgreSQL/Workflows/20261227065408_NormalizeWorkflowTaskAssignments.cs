using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Villsource.BuzMag.Migrations.PostgreSQL.Workflows;

public partial class NormalizeWorkflowTaskAssignments : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // Rename in place. The old CLR WorkflowTask represented the child row.
        migrationBuilder.Sql("""
            ALTER TABLE workflows."Tasks" RENAME TO "WorkflowTasks";
            ALTER TABLE workflows."TaskAssignments" RENAME TO "WorkflowTaskAssignments";
            ALTER TABLE workflows."WorkflowTasks" RENAME CONSTRAINT "PK_Tasks" TO "PK_WorkflowTasks";
            ALTER TABLE workflows."WorkflowTaskAssignments" RENAME CONSTRAINT "PK_TaskAssignments" TO "PK_WorkflowTaskAssignments";
            ALTER TABLE workflows."WorkflowTaskAssignments" RENAME COLUMN "DocumentTaskId" TO "WorkflowTaskId";
            ALTER TABLE workflows."WorkflowTaskAssignments" RENAME CONSTRAINT "FK_TaskAssignments_Tasks_DocumentTaskId"
                TO "FK_WorkflowTaskAssignments_WorkflowTasks_WorkflowTaskId";
            ALTER INDEX workflows."UX_Tasks_Document" RENAME TO "UX_WorkflowTasks_Document";
            ALTER INDEX workflows."IX_Tasks_ReferenceId" RENAME TO "IX_WorkflowTasks_ReferenceId";
            ALTER INDEX workflows."IX_Tasks_TenantId_InstanceId" RENAME TO "IX_WorkflowTasks_TenantId_InstanceId";
            ALTER INDEX workflows."IX_Tasks_TenantId_InitiatorUserId_CreatedAtUtc" RENAME TO "IX_WorkflowTasks_TenantId_InitiatorUserId_CreatedAtUtc";
            ALTER INDEX workflows."IX_TaskAssignments_DocumentTaskId" RENAME TO "IX_WorkflowTaskAssignments_WorkflowTaskId";
            ALTER INDEX workflows."IX_TaskAssignments_ReferenceId" RENAME TO "IX_WorkflowTaskAssignments_ReferenceId";
            ALTER INDEX workflows."IX_TaskAssignments_TenantId_AssigneeUserId_Status_CreatedAtUtc" RENAME TO "IX_WorkflowTaskAssignments_TenantId_AssigneeUserId_Status_Crea~";
            ALTER INDEX workflows."IX_TaskAssignments_TenantId_InstanceId_ActivityExecutionId" RENAME TO "IX_WorkflowTaskAssignments_TenantId_InstanceId_ActivityExecuti~";
            ALTER INDEX workflows."IX_TaskAssignments_TenantId_Status_Id" RENAME TO "IX_WorkflowTaskAssignments_TenantId_Status_Id";

            ALTER TABLE workflows."WorkflowTaskAssignments"
                ALTER COLUMN "DocumentId" DROP NOT NULL, ALTER COLUMN "Title" DROP NOT NULL;

            -- Compact identical defaults without losing parallel review labels or references.
            UPDATE workflows."WorkflowTaskAssignments" a
            SET "Title" = NULLIF(a."Title", t."Title"),
                "DocumentId" = NULLIF(a."DocumentId", t."DocumentId"),
                "DocumentNumber" = NULLIF(a."DocumentNumber", t."DocumentNumber")
            FROM workflows."WorkflowTasks" t
            WHERE t."Id" = a."WorkflowTaskId" AND t."TenantId" = a."TenantId";

            ALTER TABLE workflows."WorkflowTaskAssignments" RENAME COLUMN "Title" TO "TitleOverride";
            ALTER TABLE workflows."WorkflowTaskAssignments" RENAME COLUMN "DocumentId" TO "DocumentIdOverride";
            ALTER TABLE workflows."WorkflowTaskAssignments" RENAME COLUMN "DocumentNumber" TO "DocumentNumberOverride";
            ALTER TABLE workflows."WorkflowTaskAssignments"
                DROP COLUMN "DefinitionId", DROP COLUMN "WorkflowVersion", DROP COLUMN "CorrelationId",
                DROP COLUMN "SourceName", DROP COLUMN "ObjectType", DROP COLUMN "OwnerUserId", DROP COLUMN "InitiatorUserId";
            ALTER TABLE workflows."WorkflowTasks"
                DROP COLUMN "AssigneeUserId", DROP COLUMN "Message", DROP COLUMN "SourceUrl", DROP COLUMN "DocumentSnapshot";
            CREATE INDEX "IX_WorkflowTasks_TenantId_OwnerUserId_CreatedAtUtc"
                ON workflows."WorkflowTasks" ("TenantId", "OwnerUserId", "CreatedAtUtc");
            CREATE INDEX "IX_WorkflowTasks_TenantId_SourceName_ObjectType_DocumentId"
                ON workflows."WorkflowTasks" ("TenantId", "SourceName", "ObjectType", "DocumentId");
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            DROP INDEX workflows."IX_WorkflowTasks_TenantId_OwnerUserId_CreatedAtUtc";
            DROP INDEX workflows."IX_WorkflowTasks_TenantId_SourceName_ObjectType_DocumentId";
            ALTER TABLE workflows."WorkflowTasks" ADD COLUMN "AssigneeUserId" uuid,
                ADD COLUMN "Message" text, ADD COLUMN "SourceUrl" text, ADD COLUMN "DocumentSnapshot" jsonb;
            ALTER TABLE workflows."WorkflowTaskAssignments" RENAME COLUMN "TitleOverride" TO "Title";
            ALTER TABLE workflows."WorkflowTaskAssignments" RENAME COLUMN "DocumentIdOverride" TO "DocumentId";
            ALTER TABLE workflows."WorkflowTaskAssignments" RENAME COLUMN "DocumentNumberOverride" TO "DocumentNumber";
            ALTER TABLE workflows."WorkflowTaskAssignments"
                ADD COLUMN "DefinitionId" text, ADD COLUMN "WorkflowVersion" integer, ADD COLUMN "CorrelationId" text,
                ADD COLUMN "SourceName" text, ADD COLUMN "ObjectType" text,
                ADD COLUMN "OwnerUserId" uuid, ADD COLUMN "InitiatorUserId" uuid;
            UPDATE workflows."WorkflowTaskAssignments" a
            SET "DefinitionId" = t."DefinitionId", "WorkflowVersion" = t."WorkflowVersion",
                "CorrelationId" = t."CorrelationId", "SourceName" = t."SourceName", "ObjectType" = t."ObjectType",
                "OwnerUserId" = t."OwnerUserId", "InitiatorUserId" = t."InitiatorUserId",
                "Title" = COALESCE(a."Title", t."Title"), "DocumentId" = COALESCE(a."DocumentId", t."DocumentId"),
                "DocumentNumber" = COALESCE(a."DocumentNumber", t."DocumentNumber")
            FROM workflows."WorkflowTasks" t
            WHERE t."Id" = a."WorkflowTaskId" AND t."TenantId" = a."TenantId";
            ALTER TABLE workflows."WorkflowTaskAssignments"
                ALTER COLUMN "DefinitionId" SET NOT NULL, ALTER COLUMN "WorkflowVersion" SET NOT NULL,
                ALTER COLUMN "CorrelationId" SET NOT NULL, ALTER COLUMN "SourceName" SET NOT NULL,
                ALTER COLUMN "ObjectType" SET NOT NULL, ALTER COLUMN "OwnerUserId" SET NOT NULL,
                ALTER COLUMN "InitiatorUserId" SET NOT NULL, ALTER COLUMN "DocumentId" SET NOT NULL,
                ALTER COLUMN "Title" SET NOT NULL;

            UPDATE workflows."WorkflowTasks" t
            SET "AssigneeUserId" = a."AssigneeUserId", "Message" = a."Message",
                "SourceUrl" = a."SourceUrl", "DocumentSnapshot" = a."DocumentSnapshot"
            FROM (
                SELECT DISTINCT ON ("WorkflowTaskId", "InstanceId") * FROM workflows."WorkflowTaskAssignments"
                ORDER BY "WorkflowTaskId", "InstanceId", "CreatedAtUtc" DESC, "Id" DESC
            ) a
            WHERE t."Id" = a."WorkflowTaskId" AND t."TenantId" = a."TenantId" AND t."InstanceId" = a."InstanceId";

            ALTER INDEX workflows."UX_WorkflowTasks_Document" RENAME TO "UX_Tasks_Document";
            ALTER INDEX workflows."IX_WorkflowTasks_ReferenceId" RENAME TO "IX_Tasks_ReferenceId";
            ALTER INDEX workflows."IX_WorkflowTasks_TenantId_InstanceId" RENAME TO "IX_Tasks_TenantId_InstanceId";
            ALTER INDEX workflows."IX_WorkflowTasks_TenantId_InitiatorUserId_CreatedAtUtc" RENAME TO "IX_Tasks_TenantId_InitiatorUserId_CreatedAtUtc";
            ALTER INDEX workflows."IX_WorkflowTaskAssignments_WorkflowTaskId" RENAME TO "IX_TaskAssignments_DocumentTaskId";
            ALTER INDEX workflows."IX_WorkflowTaskAssignments_ReferenceId" RENAME TO "IX_TaskAssignments_ReferenceId";
            ALTER INDEX workflows."IX_WorkflowTaskAssignments_TenantId_AssigneeUserId_Status_Crea~" RENAME TO "IX_TaskAssignments_TenantId_AssigneeUserId_Status_CreatedAtUtc";
            ALTER INDEX workflows."IX_WorkflowTaskAssignments_TenantId_InstanceId_ActivityExecuti~" RENAME TO "IX_TaskAssignments_TenantId_InstanceId_ActivityExecutionId";
            ALTER INDEX workflows."IX_WorkflowTaskAssignments_TenantId_Status_Id" RENAME TO "IX_TaskAssignments_TenantId_Status_Id";
            ALTER TABLE workflows."WorkflowTaskAssignments" RENAME COLUMN "WorkflowTaskId" TO "DocumentTaskId";
            ALTER TABLE workflows."WorkflowTaskAssignments" RENAME CONSTRAINT "FK_WorkflowTaskAssignments_WorkflowTasks_WorkflowTaskId"
                TO "FK_TaskAssignments_Tasks_DocumentTaskId";
            ALTER TABLE workflows."WorkflowTaskAssignments" RENAME CONSTRAINT "PK_WorkflowTaskAssignments" TO "PK_TaskAssignments";
            ALTER TABLE workflows."WorkflowTasks" RENAME CONSTRAINT "PK_WorkflowTasks" TO "PK_Tasks";
            ALTER TABLE workflows."WorkflowTaskAssignments" RENAME TO "TaskAssignments";
            ALTER TABLE workflows."WorkflowTasks" RENAME TO "Tasks";
            CREATE INDEX "IX_TaskAssignments_TenantId_InitiatorUserId_CreatedAtUtc"
                ON workflows."TaskAssignments" ("TenantId", "InitiatorUserId", "CreatedAtUtc");
            CREATE INDEX "IX_TaskAssignments_TenantId_OwnerUserId_CreatedAtUtc"
                ON workflows."TaskAssignments" ("TenantId", "OwnerUserId", "CreatedAtUtc");
            CREATE INDEX "IX_TaskAssignments_TenantId_SourceName_ObjectType_DocumentId"
                ON workflows."TaskAssignments" ("TenantId", "SourceName", "ObjectType", "DocumentId");
            """);
    }
}
