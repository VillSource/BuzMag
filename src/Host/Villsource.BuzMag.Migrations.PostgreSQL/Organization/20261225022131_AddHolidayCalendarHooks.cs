using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Villsource.BuzMag.Migrations.PostgreSQL.Organization
{
    /// <inheritdoc />
    public partial class AddHolidayCalendarHooks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DocumentTypes",
                schema: "organization");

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

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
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

            migrationBuilder.CreateTable(
                name: "DocumentTypes",
                schema: "organization",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    ModuleName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DocumentTypes", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DocumentTypes_Code",
                schema: "organization",
                table: "DocumentTypes",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DocumentTypes_ModuleName",
                schema: "organization",
                table: "DocumentTypes",
                column: "ModuleName");
        }
    }
}
