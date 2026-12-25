using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Villsource.BuzMag.Migrations.PostgreSQL.Leave
{
    /// <inheritdoc />
    public partial class RefactorCrossModuleKeysToRefId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_LeaveWorkflowBindings_TriggerKey_IsActive_LeaveTypeId_Branc~",
                schema: "leave",
                table: "LeaveWorkflowBindings");

            migrationBuilder.DropIndex(
                name: "IX_LeaveRequests_EmployeeId_Status_StartDate_EndDate",
                schema: "leave",
                table: "LeaveRequests");

            migrationBuilder.DropIndex(
                name: "IX_LeaveBalances_EmployeeId_LeaveTypeId_PolicyYear",
                schema: "leave",
                table: "LeaveBalances");

            migrationBuilder.DropColumn(
                name: "BranchId",
                schema: "leave",
                table: "LeaveWorkflowBindings");

            migrationBuilder.DropColumn(
                name: "EmployeeId",
                schema: "leave",
                table: "LeaveRequests");

            migrationBuilder.DropColumn(
                name: "ShiftDefinitionId",
                schema: "leave",
                table: "LeaveRequestDays");

            migrationBuilder.DropColumn(
                name: "EmployeeId",
                schema: "leave",
                table: "LeaveBalances");

            migrationBuilder.AddColumn<string>(
                name: "BranchRefId",
                schema: "leave",
                table: "LeaveWorkflowBindings",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EmployeeRefId",
                schema: "leave",
                table: "LeaveRequests",
                type: "character varying(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "ShiftDefinitionRefId",
                schema: "leave",
                table: "LeaveRequestDays",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EmployeeRefId",
                schema: "leave",
                table: "LeaveBalances",
                type: "character varying(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "IX_LeaveWorkflowBindings_TriggerKey_IsActive_LeaveTypeId_Branc~",
                schema: "leave",
                table: "LeaveWorkflowBindings",
                columns: new[] { "TriggerKey", "IsActive", "LeaveTypeId", "BranchRefId", "Priority" });

            migrationBuilder.CreateIndex(
                name: "IX_LeaveRequests_EmployeeRefId_Status_StartDate_EndDate",
                schema: "leave",
                table: "LeaveRequests",
                columns: new[] { "EmployeeRefId", "Status", "StartDate", "EndDate" });

            migrationBuilder.CreateIndex(
                name: "IX_LeaveBalances_EmployeeRefId_LeaveTypeId_PolicyYear",
                schema: "leave",
                table: "LeaveBalances",
                columns: new[] { "EmployeeRefId", "LeaveTypeId", "PolicyYear", "TenantId" },
                unique: true,
                filter: "\"IsDeleted\" = FALSE");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_LeaveWorkflowBindings_TriggerKey_IsActive_LeaveTypeId_Branc~",
                schema: "leave",
                table: "LeaveWorkflowBindings");

            migrationBuilder.DropIndex(
                name: "IX_LeaveRequests_EmployeeRefId_Status_StartDate_EndDate",
                schema: "leave",
                table: "LeaveRequests");

            migrationBuilder.DropIndex(
                name: "IX_LeaveBalances_EmployeeRefId_LeaveTypeId_PolicyYear",
                schema: "leave",
                table: "LeaveBalances");

            migrationBuilder.DropColumn(
                name: "BranchRefId",
                schema: "leave",
                table: "LeaveWorkflowBindings");

            migrationBuilder.DropColumn(
                name: "EmployeeRefId",
                schema: "leave",
                table: "LeaveRequests");

            migrationBuilder.DropColumn(
                name: "ShiftDefinitionRefId",
                schema: "leave",
                table: "LeaveRequestDays");

            migrationBuilder.DropColumn(
                name: "EmployeeRefId",
                schema: "leave",
                table: "LeaveBalances");

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                schema: "leave",
                table: "LeaveWorkflowBindings",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "EmployeeId",
                schema: "leave",
                table: "LeaveRequests",
                type: "uuid",
                nullable: false,
                defaultValue: Guid.Empty);

            migrationBuilder.AddColumn<Guid>(
                name: "ShiftDefinitionId",
                schema: "leave",
                table: "LeaveRequestDays",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "EmployeeId",
                schema: "leave",
                table: "LeaveBalances",
                type: "uuid",
                nullable: false,
                defaultValue: Guid.Empty);

            migrationBuilder.CreateIndex(
                name: "IX_LeaveWorkflowBindings_TriggerKey_IsActive_LeaveTypeId_Branc~",
                schema: "leave",
                table: "LeaveWorkflowBindings",
                columns: new[] { "TriggerKey", "IsActive", "LeaveTypeId", "BranchId", "Priority" });

            migrationBuilder.CreateIndex(
                name: "IX_LeaveRequests_EmployeeId_Status_StartDate_EndDate",
                schema: "leave",
                table: "LeaveRequests",
                columns: new[] { "EmployeeId", "Status", "StartDate", "EndDate" });

            migrationBuilder.CreateIndex(
                name: "IX_LeaveBalances_EmployeeId_LeaveTypeId_PolicyYear",
                schema: "leave",
                table: "LeaveBalances",
                columns: new[] { "EmployeeId", "LeaveTypeId", "PolicyYear", "TenantId" },
                unique: true,
                filter: "\"IsDeleted\" = FALSE");
        }
    }
}
