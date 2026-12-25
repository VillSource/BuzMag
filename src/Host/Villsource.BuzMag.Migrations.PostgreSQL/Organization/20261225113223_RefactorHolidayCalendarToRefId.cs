using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Villsource.BuzMag.Migrations.PostgreSQL.Organization
{
    /// <inheritdoc />
    public partial class RefactorHolidayCalendarToRefId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_TaxBranches_HolidayCalendarId",
                schema: "organization",
                table: "TaxBranches");

            migrationBuilder.DropIndex(
                name: "IX_LegalEntities_HolidayCalendarId",
                schema: "organization",
                table: "LegalEntities");

            migrationBuilder.DropColumn(
                name: "HolidayCalendarId",
                schema: "organization",
                table: "TaxBranches");

            migrationBuilder.DropColumn(
                name: "HolidayCalendarId",
                schema: "organization",
                table: "LegalEntities");

            migrationBuilder.AddColumn<string>(
                name: "HolidayCalendarRefId",
                schema: "organization",
                table: "TaxBranches",
                type: "character varying(11)",
                maxLength: 11,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "HolidayCalendarRefId",
                schema: "organization",
                table: "LegalEntities",
                type: "character varying(11)",
                maxLength: 11,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_TaxBranches_HolidayCalendarRefId",
                schema: "organization",
                table: "TaxBranches",
                column: "HolidayCalendarRefId");

            migrationBuilder.CreateIndex(
                name: "IX_LegalEntities_HolidayCalendarRefId",
                schema: "organization",
                table: "LegalEntities",
                column: "HolidayCalendarRefId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_TaxBranches_HolidayCalendarRefId",
                schema: "organization",
                table: "TaxBranches");

            migrationBuilder.DropIndex(
                name: "IX_LegalEntities_HolidayCalendarRefId",
                schema: "organization",
                table: "LegalEntities");

            migrationBuilder.DropColumn(
                name: "HolidayCalendarRefId",
                schema: "organization",
                table: "TaxBranches");

            migrationBuilder.DropColumn(
                name: "HolidayCalendarRefId",
                schema: "organization",
                table: "LegalEntities");

            migrationBuilder.AddColumn<Guid>(
                name: "HolidayCalendarId",
                schema: "organization",
                table: "TaxBranches",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "HolidayCalendarId",
                schema: "organization",
                table: "LegalEntities",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_TaxBranches_HolidayCalendarId",
                schema: "organization",
                table: "TaxBranches",
                column: "HolidayCalendarId");

            migrationBuilder.CreateIndex(
                name: "IX_LegalEntities_HolidayCalendarId",
                schema: "organization",
                table: "LegalEntities",
                column: "HolidayCalendarId");
        }
    }
}
