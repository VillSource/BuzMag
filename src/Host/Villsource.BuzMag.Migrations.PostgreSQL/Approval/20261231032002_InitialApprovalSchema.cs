using System;
using System.Text.Json;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Villsource.BuzMag.Migrations.PostgreSQL.Approval
{
    /// <inheritdoc />
    public partial class InitialApprovalSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "approval");

            migrationBuilder.CreateTable(
                name: "ApprovalDocuments",
                schema: "approval",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ReferenceId = table.Column<string>(type: "character varying(11)", maxLength: 11, nullable: false),
                    Source = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    DocumentType = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    DocumentNo = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    SourceDocumentRefId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    SourceUrl = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                    AttemptNo = table.Column<int>(type: "integer", nullable: false),
                    Title = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    AnchorPersonRefId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    AnchorUserId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    AnchorName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    InitiatorPersonRefId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    InitiatorUserId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    InitiatorName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    IsOnBehalf = table.Column<bool>(type: "boolean", nullable: false),
                    Payload = table.Column<JsonDocument>(type: "jsonb", nullable: false),
                    Status = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    BusinessStatus = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    CurrentStageName = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    FinalOutcome = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    FinalActorUserId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    FinalActorPersonRefId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    FinalComment = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    ResultPayload = table.Column<JsonDocument>(type: "jsonb", nullable: true),
                    WorkflowDefinitionId = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    WorkflowInstanceId = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    SubmittedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CompletedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    NextLogSequenceNo = table.Column<int>(type: "integer", nullable: false),
                    CreatedOnUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModifiedOnUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedOnUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    DeletedBy = table.Column<string>(type: "text", nullable: true),
                    TenantId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ApprovalDocuments", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ApprovalLogs",
                schema: "approval",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ApprovalDocumentId = table.Column<Guid>(type: "uuid", nullable: false),
                    ApprovalStageId = table.Column<Guid>(type: "uuid", nullable: true),
                    ApprovalReviewId = table.Column<Guid>(type: "uuid", nullable: true),
                    SequenceNo = table.Column<int>(type: "integer", nullable: false),
                    EventType = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Action = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    ActorUserId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    ActorPersonRefId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    ActorName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    OnBehalfOfPersonRefId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    Comment = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    Data = table.Column<JsonDocument>(type: "jsonb", nullable: true),
                    OccurredAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    TenantId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ApprovalLogs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ApprovalLogs_ApprovalDocuments_ApprovalDocumentId",
                        column: x => x.ApprovalDocumentId,
                        principalSchema: "approval",
                        principalTable: "ApprovalDocuments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ApprovalStages",
                schema: "approval",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ReferenceId = table.Column<string>(type: "character varying(11)", maxLength: 11, nullable: false),
                    ApprovalDocumentId = table.Column<Guid>(type: "uuid", nullable: false),
                    StageOrder = table.Column<int>(type: "integer", nullable: false),
                    StageName = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    Instructions = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    Mode = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    RequiredCount = table.Column<int>(type: "integer", nullable: false),
                    RequiredPercent = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    ShortCircuitActions = table.Column<JsonDocument>(type: "jsonb", nullable: false),
                    AllowedActions = table.Column<JsonDocument>(type: "jsonb", nullable: false),
                    AllowWithdrawal = table.Column<bool>(type: "boolean", nullable: false),
                    Status = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Outcome = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    BookmarkId = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    OpenedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    DueAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CompletedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    TenantId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ApprovalStages", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ApprovalStages_ApprovalDocuments_ApprovalDocumentId",
                        column: x => x.ApprovalDocumentId,
                        principalSchema: "approval",
                        principalTable: "ApprovalDocuments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ApprovalReviews",
                schema: "approval",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ReferenceId = table.Column<string>(type: "character varying(11)", maxLength: 11, nullable: false),
                    ApprovalDocumentId = table.Column<Guid>(type: "uuid", nullable: false),
                    ApprovalStageId = table.Column<Guid>(type: "uuid", nullable: false),
                    ReviewerUserId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    ReviewerPersonRefId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    ReviewerName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    ResolvedByRule = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    DelegatedFromPersonRefId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    DelegatedFromName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    Status = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Decision = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    IsCustomAction = table.Column<bool>(type: "boolean", nullable: false),
                    Comment = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    ActionInput = table.Column<JsonDocument>(type: "jsonb", nullable: true),
                    ActionedByUserId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    ActionedByPersonRefId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    BookmarkIdOverride = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    AssignedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    DueAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ReviewedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    TenantId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ApprovalReviews", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ApprovalReviews_ApprovalDocuments_ApprovalDocumentId",
                        column: x => x.ApprovalDocumentId,
                        principalSchema: "approval",
                        principalTable: "ApprovalDocuments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ApprovalReviews_ApprovalStages_ApprovalStageId",
                        column: x => x.ApprovalStageId,
                        principalSchema: "approval",
                        principalTable: "ApprovalStages",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ApprovalDocuments_TenantId_AnchorPersonRefId",
                schema: "approval",
                table: "ApprovalDocuments",
                columns: new[] { "TenantId", "AnchorPersonRefId" });

            migrationBuilder.CreateIndex(
                name: "IX_ApprovalDocuments_TenantId_AnchorUserId",
                schema: "approval",
                table: "ApprovalDocuments",
                columns: new[] { "TenantId", "AnchorUserId" });

            migrationBuilder.CreateIndex(
                name: "IX_ApprovalDocuments_TenantId_InitiatorUserId",
                schema: "approval",
                table: "ApprovalDocuments",
                columns: new[] { "TenantId", "InitiatorUserId" });

            migrationBuilder.CreateIndex(
                name: "IX_ApprovalDocuments_TenantId_ReferenceId",
                schema: "approval",
                table: "ApprovalDocuments",
                columns: new[] { "TenantId", "ReferenceId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ApprovalDocuments_TenantId_Source_DocumentType_DocumentNo_A~",
                schema: "approval",
                table: "ApprovalDocuments",
                columns: new[] { "TenantId", "Source", "DocumentType", "DocumentNo", "AttemptNo" },
                unique: true,
                filter: "\"IsDeleted\" = FALSE");

            migrationBuilder.CreateIndex(
                name: "IX_ApprovalDocuments_TenantId_WorkflowInstanceId",
                schema: "approval",
                table: "ApprovalDocuments",
                columns: new[] { "TenantId", "WorkflowInstanceId" });

            migrationBuilder.CreateIndex(
                name: "ux_approval_documents_active_source_doc",
                schema: "approval",
                table: "ApprovalDocuments",
                columns: new[] { "TenantId", "Source", "DocumentType", "DocumentNo" },
                unique: true,
                filter: "\"Status\" IN ('Submitted', 'InReview') AND \"IsDeleted\" = FALSE");

            migrationBuilder.CreateIndex(
                name: "IX_ApprovalLogs_ApprovalDocumentId_OccurredAtUtc",
                schema: "approval",
                table: "ApprovalLogs",
                columns: new[] { "ApprovalDocumentId", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_ApprovalLogs_ApprovalDocumentId_SequenceNo",
                schema: "approval",
                table: "ApprovalLogs",
                columns: new[] { "ApprovalDocumentId", "SequenceNo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ApprovalReviews_ApprovalDocumentId_Status",
                schema: "approval",
                table: "ApprovalReviews",
                columns: new[] { "ApprovalDocumentId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_ApprovalReviews_ApprovalStageId_Status",
                schema: "approval",
                table: "ApprovalReviews",
                columns: new[] { "ApprovalStageId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_ApprovalReviews_TenantId_ReferenceId",
                schema: "approval",
                table: "ApprovalReviews",
                columns: new[] { "TenantId", "ReferenceId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ApprovalReviews_TenantId_ReviewerUserId_Status_AssignedAtUtc",
                schema: "approval",
                table: "ApprovalReviews",
                columns: new[] { "TenantId", "ReviewerUserId", "Status", "AssignedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_ApprovalStages_ApprovalDocumentId_StageOrder",
                schema: "approval",
                table: "ApprovalStages",
                columns: new[] { "ApprovalDocumentId", "StageOrder" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ApprovalStages_ApprovalDocumentId_Status",
                schema: "approval",
                table: "ApprovalStages",
                columns: new[] { "ApprovalDocumentId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_ApprovalStages_TenantId_ReferenceId",
                schema: "approval",
                table: "ApprovalStages",
                columns: new[] { "TenantId", "ReferenceId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ApprovalLogs",
                schema: "approval");

            migrationBuilder.DropTable(
                name: "ApprovalReviews",
                schema: "approval");

            migrationBuilder.DropTable(
                name: "ApprovalStages",
                schema: "approval");

            migrationBuilder.DropTable(
                name: "ApprovalDocuments",
                schema: "approval");
        }
    }
}
