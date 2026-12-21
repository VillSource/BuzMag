using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Villsource.BuzMag.Migrations.PostgreSQL.People
{
    /// <inheritdoc />
    public partial class Init : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "people");

            migrationBuilder.CreateTable(
                name: "Persons",
                schema: "people",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ReferenceId = table.Column<string>(type: "character varying(11)", maxLength: 11, nullable: false),
                    UserId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    Title = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    FirstName = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    MiddleName = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                    LastName = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    InternationalTitle = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    InternationalFirstName = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    InternationalMiddleName = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                    InternationalLastName = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    Nickname = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    PrimaryWorkEmail = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    PersonalEmail = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    WorkPhone = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    MobilePhone = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    AvatarFileRefId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    CurrentAddress_RawAddress = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    CurrentAddress_HouseNo = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    CurrentAddress_Building = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    CurrentAddress_Moo = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true),
                    CurrentAddress_Soi = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    CurrentAddress_Road = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    CurrentAddress_SubDistrict = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    CurrentAddress_District = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    CurrentAddress_Province = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    CurrentAddress_PostalCode = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true),
                    CurrentAddress_Country = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    DateOfBirth = table.Column<DateOnly>(type: "date", nullable: true),
                    Gender = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    NationalityCode = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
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
                    table.PrimaryKey("PK_Persons", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "WorkforceTransactions",
                schema: "people",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ReferenceId = table.Column<string>(type: "character varying(11)", maxLength: 11, nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    PersonRefId = table.Column<string>(type: "character varying(11)", maxLength: 11, nullable: false),
                    WorkRelationshipId = table.Column<Guid>(type: "uuid", nullable: true),
                    WorkRelationshipRefId = table.Column<string>(type: "character varying(11)", maxLength: 11, nullable: true),
                    LegalEntityRefId = table.Column<string>(type: "character varying(11)", maxLength: 11, nullable: true),
                    ActionType = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    LifecycleState = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    ReasonCode = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Summary = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    Notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    EffectiveDateUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    RecordedOnUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    SourceChannel = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    SourceDocumentRef = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    InitiatedByUserId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    ApprovedByUserId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    CorrectionOfTransactionId = table.Column<Guid>(type: "uuid", nullable: true),
                    CorrectionOfTransactionRefId = table.Column<string>(type: "character varying(11)", maxLength: 11, nullable: true),
                    BeforeSnapshotJson = table.Column<string>(type: "jsonb", nullable: true),
                    AfterSnapshotJson = table.Column<string>(type: "jsonb", nullable: true),
                    CreatedOnUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModifiedOnUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true),
                    TenantId = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkforceTransactions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "EmergencyContacts",
                schema: "people",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ReferenceId = table.Column<string>(type: "character varying(11)", maxLength: 11, nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    ContactName = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    Relationship = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    PrimaryPhone = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    SecondaryPhone = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    PriorityOrder = table.Column<int>(type: "integer", nullable: false),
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
                    table.PrimaryKey("PK_EmergencyContacts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EmergencyContacts_Persons_PersonId",
                        column: x => x.PersonId,
                        principalSchema: "people",
                        principalTable: "Persons",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PersonIdentifications",
                schema: "people",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ReferenceId = table.Column<string>(type: "character varying(11)", maxLength: 11, nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    IdentificationType = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    IssuingCountryCode = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: false),
                    DocumentNumber = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    IssuedDate = table.Column<DateOnly>(type: "date", nullable: true),
                    ExpiryDate = table.Column<DateOnly>(type: "date", nullable: true),
                    IsPrimary = table.Column<bool>(type: "boolean", nullable: false),
                    AttachmentFileRefId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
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
                    table.PrimaryKey("PK_PersonIdentifications", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PersonIdentifications_Persons_PersonId",
                        column: x => x.PersonId,
                        principalSchema: "people",
                        principalTable: "Persons",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PersonNameHistories",
                schema: "people",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ReferenceId = table.Column<string>(type: "character varying(11)", maxLength: 11, nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    Title = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    FirstName = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    MiddleName = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                    LastName = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    InternationalTitle = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    InternationalFirstName = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    InternationalMiddleName = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                    InternationalLastName = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    EffectiveFrom = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    EffectiveTo = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ChangeReason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    SourceTransactionId = table.Column<Guid>(type: "uuid", nullable: true),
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
                    table.PrimaryKey("PK_PersonNameHistories", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PersonNameHistories_Persons_PersonId",
                        column: x => x.PersonId,
                        principalSchema: "people",
                        principalTable: "Persons",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "WorkRelationships",
                schema: "people",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ReferenceId = table.Column<string>(type: "character varying(11)", maxLength: 11, nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    LegalEntityRefId = table.Column<string>(type: "character varying(11)", maxLength: 11, nullable: false),
                    WorkerCode = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    WorkerType = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    EngagementCategory = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    AgencyVendorRefId = table.Column<string>(type: "character varying(11)", maxLength: 11, nullable: true),
                    CurrentStatus = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    OriginalHireDate = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    HireDate = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ProbationEndDate = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ExpectedEndDate = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    TerminationDate = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    TerminationCategory = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    TerminationReason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    NoticePeriodDays = table.Column<int>(type: "integer", nullable: true),
                    IsEligibleForRehire = table.Column<bool>(type: "boolean", nullable: true),
                    IsPrimaryRelationship = table.Column<bool>(type: "boolean", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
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
                    table.PrimaryKey("PK_WorkRelationships", x => x.Id);
                    table.ForeignKey(
                        name: "FK_WorkRelationships_Persons_PersonId",
                        column: x => x.PersonId,
                        principalSchema: "people",
                        principalTable: "Persons",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CostAllocationSchedules",
                schema: "people",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ReferenceId = table.Column<string>(type: "character varying(11)", maxLength: 11, nullable: false),
                    WorkRelationshipId = table.Column<Guid>(type: "uuid", nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    EffectiveFrom = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    EffectiveTo = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    Reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    SourceTransactionId = table.Column<Guid>(type: "uuid", nullable: true),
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
                    table.PrimaryKey("PK_CostAllocationSchedules", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CostAllocationSchedules_WorkRelationships_WorkRelationshipId",
                        column: x => x.WorkRelationshipId,
                        principalSchema: "people",
                        principalTable: "WorkRelationships",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PositionAssignments",
                schema: "people",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ReferenceId = table.Column<string>(type: "character varying(11)", maxLength: 11, nullable: false),
                    WorkRelationshipId = table.Column<Guid>(type: "uuid", nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    LegalEntityRefId = table.Column<string>(type: "character varying(11)", maxLength: 11, nullable: false),
                    OrgUnitRefId = table.Column<string>(type: "character varying(11)", maxLength: 11, nullable: false),
                    PositionRefId = table.Column<string>(type: "character varying(11)", maxLength: 11, nullable: false),
                    PositionCode = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    PositionTitle = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    DefaultCostCenterRefId = table.Column<string>(type: "character varying(11)", maxLength: 11, nullable: true),
                    WorkLocationTaxBranchRefId = table.Column<string>(type: "character varying(11)", maxLength: 11, nullable: true),
                    AssignmentType = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    IsPrimary = table.Column<bool>(type: "boolean", nullable: false),
                    ConsumesHeadcount = table.Column<bool>(type: "boolean", nullable: false),
                    FtePercentage = table.Column<decimal>(type: "numeric(6,2)", precision: 6, scale: 2, nullable: false),
                    EffectiveFrom = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    EffectiveTo = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    Reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    SourceTransactionId = table.Column<Guid>(type: "uuid", nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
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
                    table.PrimaryKey("PK_PositionAssignments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PositionAssignments_WorkRelationships_WorkRelationshipId",
                        column: x => x.WorkRelationshipId,
                        principalSchema: "people",
                        principalTable: "WorkRelationships",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "WorkRelationshipPeriods",
                schema: "people",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ReferenceId = table.Column<string>(type: "character varying(11)", maxLength: 11, nullable: false),
                    WorkRelationshipId = table.Column<Guid>(type: "uuid", nullable: false),
                    Status = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    EngagementCategory = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    EffectiveFrom = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    EffectiveTo = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ReasonCode = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    SourceTransactionId = table.Column<Guid>(type: "uuid", nullable: true),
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
                    table.PrimaryKey("PK_WorkRelationshipPeriods", x => x.Id);
                    table.ForeignKey(
                        name: "FK_WorkRelationshipPeriods_WorkRelationships_WorkRelationshipId",
                        column: x => x.WorkRelationshipId,
                        principalSchema: "people",
                        principalTable: "WorkRelationships",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CostAllocationLines",
                schema: "people",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ScheduleId = table.Column<Guid>(type: "uuid", nullable: false),
                    CostCenterRefId = table.Column<string>(type: "character varying(11)", maxLength: 11, nullable: false),
                    CostCenterCode = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Percentage = table.Column<decimal>(type: "numeric(6,2)", precision: 6, scale: 2, nullable: false),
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
                    table.PrimaryKey("PK_CostAllocationLines", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CostAllocationLines_CostAllocationSchedules_ScheduleId",
                        column: x => x.ScheduleId,
                        principalSchema: "people",
                        principalTable: "CostAllocationSchedules",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CostAllocationLines_ScheduleId_CostCenterRefId",
                schema: "people",
                table: "CostAllocationLines",
                columns: new[] { "ScheduleId", "CostCenterRefId", "TenantId" },
                unique: true,
                filter: "\"IsDeleted\" = FALSE");

            migrationBuilder.CreateIndex(
                name: "IX_CostAllocationSchedules_ReferenceId",
                schema: "people",
                table: "CostAllocationSchedules",
                columns: new[] { "ReferenceId", "TenantId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CostAllocationSchedules_WorkRelationshipId_EffectiveFrom_Ef~",
                schema: "people",
                table: "CostAllocationSchedules",
                columns: new[] { "WorkRelationshipId", "EffectiveFrom", "EffectiveTo" },
                filter: "\"IsDeleted\" = FALSE");

            migrationBuilder.CreateIndex(
                name: "IX_EmergencyContacts_PersonId_PriorityOrder",
                schema: "people",
                table: "EmergencyContacts",
                columns: new[] { "PersonId", "PriorityOrder" },
                filter: "\"IsDeleted\" = FALSE");

            migrationBuilder.CreateIndex(
                name: "IX_EmergencyContacts_ReferenceId",
                schema: "people",
                table: "EmergencyContacts",
                columns: new[] { "ReferenceId", "TenantId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PersonIdentifications_PersonId_IdentificationType",
                schema: "people",
                table: "PersonIdentifications",
                columns: new[] { "PersonId", "IdentificationType" },
                filter: "\"IsDeleted\" = FALSE");

            migrationBuilder.CreateIndex(
                name: "IX_PersonIdentifications_ReferenceId",
                schema: "people",
                table: "PersonIdentifications",
                columns: new[] { "ReferenceId", "TenantId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PersonNameHistories_PersonId_EffectiveFrom_EffectiveTo",
                schema: "people",
                table: "PersonNameHistories",
                columns: new[] { "PersonId", "EffectiveFrom", "EffectiveTo" },
                filter: "\"IsDeleted\" = FALSE");

            migrationBuilder.CreateIndex(
                name: "IX_PersonNameHistories_ReferenceId",
                schema: "people",
                table: "PersonNameHistories",
                columns: new[] { "ReferenceId", "TenantId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Persons_IsActive_LastName_FirstName",
                schema: "people",
                table: "Persons",
                columns: new[] { "IsActive", "LastName", "FirstName" },
                filter: "\"IsDeleted\" = FALSE");

            migrationBuilder.CreateIndex(
                name: "IX_Persons_PrimaryWorkEmail",
                schema: "people",
                table: "Persons",
                column: "PrimaryWorkEmail",
                filter: "\"IsDeleted\" = FALSE");

            migrationBuilder.CreateIndex(
                name: "IX_Persons_ReferenceId",
                schema: "people",
                table: "Persons",
                columns: new[] { "ReferenceId", "TenantId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Persons_UserId",
                schema: "people",
                table: "Persons",
                columns: new[] { "UserId", "TenantId" },
                unique: true,
                filter: "\"UserId\" IS NOT NULL AND \"IsDeleted\" = FALSE");

            migrationBuilder.CreateIndex(
                name: "IX_PositionAssignments_PersonId_EffectiveFrom_EffectiveTo",
                schema: "people",
                table: "PositionAssignments",
                columns: new[] { "PersonId", "EffectiveFrom", "EffectiveTo" },
                filter: "\"IsDeleted\" = FALSE");

            migrationBuilder.CreateIndex(
                name: "IX_PositionAssignments_PositionRefId_ConsumesHeadcount_Effecti~",
                schema: "people",
                table: "PositionAssignments",
                columns: new[] { "PositionRefId", "ConsumesHeadcount", "EffectiveFrom", "EffectiveTo" },
                filter: "\"IsDeleted\" = FALSE");

            migrationBuilder.CreateIndex(
                name: "IX_PositionAssignments_ReferenceId",
                schema: "people",
                table: "PositionAssignments",
                columns: new[] { "ReferenceId", "TenantId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PositionAssignments_WorkRelationshipId_IsPrimary_EffectiveF~",
                schema: "people",
                table: "PositionAssignments",
                columns: new[] { "WorkRelationshipId", "IsPrimary", "EffectiveFrom", "EffectiveTo" },
                filter: "\"IsDeleted\" = FALSE");

            migrationBuilder.CreateIndex(
                name: "IX_WorkforceTransactions_LifecycleState_EffectiveDateUtc",
                schema: "people",
                table: "WorkforceTransactions",
                columns: new[] { "LifecycleState", "EffectiveDateUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_WorkforceTransactions_PersonId_EffectiveDateUtc_RecordedOnU~",
                schema: "people",
                table: "WorkforceTransactions",
                columns: new[] { "PersonId", "EffectiveDateUtc", "RecordedOnUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_WorkforceTransactions_ReferenceId",
                schema: "people",
                table: "WorkforceTransactions",
                columns: new[] { "ReferenceId", "TenantId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WorkforceTransactions_WorkRelationshipId_EffectiveDateUtc",
                schema: "people",
                table: "WorkforceTransactions",
                columns: new[] { "WorkRelationshipId", "EffectiveDateUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_WorkRelationshipPeriods_ReferenceId",
                schema: "people",
                table: "WorkRelationshipPeriods",
                columns: new[] { "ReferenceId", "TenantId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WorkRelationshipPeriods_WorkRelationshipId_EffectiveFrom_Ef~",
                schema: "people",
                table: "WorkRelationshipPeriods",
                columns: new[] { "WorkRelationshipId", "EffectiveFrom", "EffectiveTo" },
                filter: "\"IsDeleted\" = FALSE");

            migrationBuilder.CreateIndex(
                name: "IX_WorkRelationships_LegalEntityRefId_CurrentStatus_WorkerType",
                schema: "people",
                table: "WorkRelationships",
                columns: new[] { "LegalEntityRefId", "CurrentStatus", "WorkerType" },
                filter: "\"IsDeleted\" = FALSE");

            migrationBuilder.CreateIndex(
                name: "IX_WorkRelationships_LegalEntityRefId_WorkerCode",
                schema: "people",
                table: "WorkRelationships",
                columns: new[] { "LegalEntityRefId", "WorkerCode", "TenantId" },
                unique: true,
                filter: "\"IsDeleted\" = FALSE");

            migrationBuilder.CreateIndex(
                name: "IX_WorkRelationships_PersonId_IsActive",
                schema: "people",
                table: "WorkRelationships",
                columns: new[] { "PersonId", "IsActive" },
                filter: "\"IsDeleted\" = FALSE");

            migrationBuilder.CreateIndex(
                name: "IX_WorkRelationships_ReferenceId",
                schema: "people",
                table: "WorkRelationships",
                columns: new[] { "ReferenceId", "TenantId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CostAllocationLines",
                schema: "people");

            migrationBuilder.DropTable(
                name: "EmergencyContacts",
                schema: "people");

            migrationBuilder.DropTable(
                name: "PersonIdentifications",
                schema: "people");

            migrationBuilder.DropTable(
                name: "PersonNameHistories",
                schema: "people");

            migrationBuilder.DropTable(
                name: "PositionAssignments",
                schema: "people");

            migrationBuilder.DropTable(
                name: "WorkforceTransactions",
                schema: "people");

            migrationBuilder.DropTable(
                name: "WorkRelationshipPeriods",
                schema: "people");

            migrationBuilder.DropTable(
                name: "CostAllocationSchedules",
                schema: "people");

            migrationBuilder.DropTable(
                name: "WorkRelationships",
                schema: "people");

            migrationBuilder.DropTable(
                name: "Persons",
                schema: "people");
        }
    }
}
