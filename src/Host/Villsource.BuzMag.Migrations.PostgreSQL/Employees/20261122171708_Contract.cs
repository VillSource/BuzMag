using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Villsource.BuzMag.Migrations.PostgreSQL.Employees
{
    /// <inheritdoc />
    public partial class Contract : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "EmployeePositionAssignments",
                schema: "employees");

            migrationBuilder.CreateTable(
                name: "Employments",
                schema: "employees",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ReferenceId = table.Column<string>(type: "character varying(11)", maxLength: 11, nullable: false),
                    EmployeeId = table.Column<Guid>(type: "uuid", nullable: false),
                    PositionRefId = table.Column<string>(type: "character varying(11)", maxLength: 11, nullable: false),
                    PositionCode = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    PositionTitle = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    LegalEntityRefId = table.Column<string>(type: "character varying(11)", maxLength: 11, nullable: false),
                    OrgUnitRefId = table.Column<string>(type: "character varying(11)", maxLength: 11, nullable: false),
                    AssignmentType = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    IsPrimary = table.Column<bool>(type: "boolean", nullable: false),
                    FtePercentage = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    EffectiveFrom = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    EffectiveTo = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    Reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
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
                    table.PrimaryKey("PK_Employments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Employments_Employees_EmployeeId",
                        column: x => x.EmployeeId,
                        principalSchema: "employees",
                        principalTable: "Employees",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "EmploymentContracts",
                schema: "employees",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ReferenceId = table.Column<string>(type: "character varying(11)", maxLength: 11, nullable: false),
                    EmployeeId = table.Column<Guid>(type: "uuid", nullable: false),
                    EmploymentId = table.Column<Guid>(type: "uuid", nullable: true),
                    LegalEntityRefId = table.Column<string>(type: "character varying(11)", maxLength: 11, nullable: false),
                    ContractNumber = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ContractType = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    StartDate = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    EndDate = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    SignedDate = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ProbationDays = table.Column<int>(type: "integer", nullable: true),
                    NoticePeriodDays = table.Column<int>(type: "integer", nullable: true),
                    BaseSalary = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    Currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: true),
                    PayFrequency = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    WorkSchedule = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    WorkLocation = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                    DocumentFileRefId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    Notes = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    TerminationDate = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    TerminationReason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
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
                    table.PrimaryKey("PK_EmploymentContracts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EmploymentContracts_Employees_EmployeeId",
                        column: x => x.EmployeeId,
                        principalSchema: "employees",
                        principalTable: "Employees",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EmploymentContracts_Employments_EmploymentId",
                        column: x => x.EmploymentId,
                        principalSchema: "employees",
                        principalTable: "Employments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateIndex(
                name: "IX_EmploymentContracts_EmployeeId_IsActive",
                schema: "employees",
                table: "EmploymentContracts",
                columns: new[] { "EmployeeId", "IsActive" },
                filter: "\"IsDeleted\" = FALSE");

            migrationBuilder.CreateIndex(
                name: "IX_EmploymentContracts_EmploymentId_IsActive",
                schema: "employees",
                table: "EmploymentContracts",
                columns: new[] { "EmploymentId", "IsActive" },
                filter: "\"EmploymentId\" IS NOT NULL AND \"IsDeleted\" = FALSE");

            migrationBuilder.CreateIndex(
                name: "IX_EmploymentContracts_LegalEntityRefId_ContractNumber",
                schema: "employees",
                table: "EmploymentContracts",
                columns: new[] { "LegalEntityRefId", "ContractNumber", "TenantId" },
                unique: true,
                filter: "\"IsDeleted\" = FALSE");

            migrationBuilder.CreateIndex(
                name: "IX_EmploymentContracts_ReferenceId",
                schema: "employees",
                table: "EmploymentContracts",
                columns: new[] { "ReferenceId", "TenantId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Employments_EmployeeId_IsActive_IsPrimary",
                schema: "employees",
                table: "Employments",
                columns: new[] { "EmployeeId", "IsActive", "IsPrimary" },
                filter: "\"IsDeleted\" = FALSE");

            migrationBuilder.CreateIndex(
                name: "IX_Employments_LegalEntityRefId_OrgUnitRefId",
                schema: "employees",
                table: "Employments",
                columns: new[] { "LegalEntityRefId", "OrgUnitRefId" },
                filter: "\"IsDeleted\" = FALSE");

            migrationBuilder.CreateIndex(
                name: "IX_Employments_PositionRefId_IsActive",
                schema: "employees",
                table: "Employments",
                columns: new[] { "PositionRefId", "IsActive" },
                filter: "\"IsDeleted\" = FALSE");

            migrationBuilder.CreateIndex(
                name: "IX_Employments_ReferenceId",
                schema: "employees",
                table: "Employments",
                columns: new[] { "ReferenceId", "TenantId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "EmploymentContracts",
                schema: "employees");

            migrationBuilder.DropTable(
                name: "Employments",
                schema: "employees");

            migrationBuilder.CreateTable(
                name: "EmployeePositionAssignments",
                schema: "employees",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EmployeeId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssignmentType = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    CreatedOnUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    DeletedBy = table.Column<string>(type: "text", nullable: true),
                    DeletedOnUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    EffectiveFrom = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    EffectiveTo = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    FtePercentage = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    IsPrimary = table.Column<bool>(type: "boolean", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true),
                    LastModifiedOnUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    LegalEntityRefId = table.Column<string>(type: "character varying(11)", maxLength: 11, nullable: false),
                    OrgUnitRefId = table.Column<string>(type: "character varying(11)", maxLength: 11, nullable: false),
                    PositionCode = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    PositionRefId = table.Column<string>(type: "character varying(11)", maxLength: 11, nullable: false),
                    PositionTitle = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    ReferenceId = table.Column<string>(type: "character varying(11)", maxLength: 11, nullable: false),
                    TenantId = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EmployeePositionAssignments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EmployeePositionAssignments_Employees_EmployeeId",
                        column: x => x.EmployeeId,
                        principalSchema: "employees",
                        principalTable: "Employees",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_EmployeePositionAssignments_EmployeeId_IsActive_IsPrimary",
                schema: "employees",
                table: "EmployeePositionAssignments",
                columns: new[] { "EmployeeId", "IsActive", "IsPrimary" },
                filter: "\"IsDeleted\" = FALSE");

            migrationBuilder.CreateIndex(
                name: "IX_EmployeePositionAssignments_LegalEntityRefId_OrgUnitRefId",
                schema: "employees",
                table: "EmployeePositionAssignments",
                columns: new[] { "LegalEntityRefId", "OrgUnitRefId" },
                filter: "\"IsDeleted\" = FALSE");

            migrationBuilder.CreateIndex(
                name: "IX_EmployeePositionAssignments_PositionRefId_IsActive",
                schema: "employees",
                table: "EmployeePositionAssignments",
                columns: new[] { "PositionRefId", "IsActive" },
                filter: "\"IsDeleted\" = FALSE");

            migrationBuilder.CreateIndex(
                name: "IX_EmployeePositionAssignments_ReferenceId",
                schema: "employees",
                table: "EmployeePositionAssignments",
                columns: new[] { "ReferenceId", "TenantId" },
                unique: true);
        }
    }
}
