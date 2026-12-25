using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Villsource.BuzMag.Migrations.PostgreSQL.TimeAttendance
{
    /// <inheritdoc />
    public partial class RefactorCrossModuleKeysToRefId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ShiftRosterEntries_EmployeeId_WorkDate",
                schema: "timeattendance",
                table: "ShiftRosterEntries");

            migrationBuilder.DropIndex(
                name: "IX_EmployeeScheduleAssignments_EmployeeId_EffectiveFrom_Effect~",
                schema: "timeattendance",
                table: "EmployeeScheduleAssignments");

            migrationBuilder.DropColumn(
                name: "EmployeeId",
                schema: "timeattendance",
                table: "ShiftRosterEntries");

            migrationBuilder.DropColumn(
                name: "EmployeeId",
                schema: "timeattendance",
                table: "EmployeeScheduleAssignments");

            migrationBuilder.DropColumn(
                name: "HolidayCalendarOverrideId",
                schema: "timeattendance",
                table: "EmployeeScheduleAssignments");

            migrationBuilder.AddColumn<string>(
                name: "EmployeeRefId",
                schema: "timeattendance",
                table: "ShiftRosterEntries",
                type: "character varying(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "EmployeeRefId",
                schema: "timeattendance",
                table: "EmployeeScheduleAssignments",
                type: "character varying(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "HolidayCalendarOverrideRefId",
                schema: "timeattendance",
                table: "EmployeeScheduleAssignments",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ShiftRosterEntries_EmployeeRefId_WorkDate",
                schema: "timeattendance",
                table: "ShiftRosterEntries",
                columns: new[] { "EmployeeRefId", "WorkDate", "TenantId" },
                unique: true,
                filter: "\"IsDeleted\" = FALSE");

            migrationBuilder.CreateIndex(
                name: "IX_EmployeeScheduleAssignments_EmployeeRefId_EffectiveFrom_Eff~",
                schema: "timeattendance",
                table: "EmployeeScheduleAssignments",
                columns: new[] { "EmployeeRefId", "EffectiveFrom", "EffectiveTo" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ShiftRosterEntries_EmployeeRefId_WorkDate",
                schema: "timeattendance",
                table: "ShiftRosterEntries");

            migrationBuilder.DropIndex(
                name: "IX_EmployeeScheduleAssignments_EmployeeRefId_EffectiveFrom_Eff~",
                schema: "timeattendance",
                table: "EmployeeScheduleAssignments");

            migrationBuilder.DropColumn(
                name: "EmployeeRefId",
                schema: "timeattendance",
                table: "ShiftRosterEntries");

            migrationBuilder.DropColumn(
                name: "EmployeeRefId",
                schema: "timeattendance",
                table: "EmployeeScheduleAssignments");

            migrationBuilder.DropColumn(
                name: "HolidayCalendarOverrideRefId",
                schema: "timeattendance",
                table: "EmployeeScheduleAssignments");

            migrationBuilder.AddColumn<Guid>(
                name: "EmployeeId",
                schema: "timeattendance",
                table: "ShiftRosterEntries",
                type: "uuid",
                nullable: false,
                defaultValue: Guid.Empty);

            migrationBuilder.AddColumn<Guid>(
                name: "EmployeeId",
                schema: "timeattendance",
                table: "EmployeeScheduleAssignments",
                type: "uuid",
                nullable: false,
                defaultValue: Guid.Empty);

            migrationBuilder.AddColumn<Guid>(
                name: "HolidayCalendarOverrideId",
                schema: "timeattendance",
                table: "EmployeeScheduleAssignments",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ShiftRosterEntries_EmployeeId_WorkDate",
                schema: "timeattendance",
                table: "ShiftRosterEntries",
                columns: new[] { "EmployeeId", "WorkDate", "TenantId" },
                unique: true,
                filter: "\"IsDeleted\" = FALSE");

            migrationBuilder.CreateIndex(
                name: "IX_EmployeeScheduleAssignments_EmployeeId_EffectiveFrom_Effect~",
                schema: "timeattendance",
                table: "EmployeeScheduleAssignments",
                columns: new[] { "EmployeeId", "EffectiveFrom", "EffectiveTo" });
        }
    }
}
