using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Villsource.BuzMag.Migrations.PostgreSQL.MasterData
{
    /// <inheritdoc />
    public partial class AddTimeZones : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "TimeZones",
                schema: "masterdata",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ReferenceId = table.Column<string>(type: "character varying(11)", maxLength: 11, nullable: false),
                    Code = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    WindowsId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    CountryCode = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: true),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    InternationalName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    StandardAbbreviation = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    DaylightAbbreviation = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    BaseUtcOffsetMinutes = table.Column<int>(type: "integer", nullable: false),
                    UtcOffsetLabel = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    SupportsDaylightSaving = table.Column<bool>(type: "boolean", nullable: false),
                    SortOrder = table.Column<int>(type: "integer", nullable: false),
                    IsSystemSeeded = table.Column<bool>(type: "boolean", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedOnUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModifiedOnUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedOnUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    DeletedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TimeZones", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TimeZones_BaseUtcOffsetMinutes",
                schema: "masterdata",
                table: "TimeZones",
                column: "BaseUtcOffsetMinutes");

            migrationBuilder.CreateIndex(
                name: "IX_TimeZones_Code",
                schema: "masterdata",
                table: "TimeZones",
                column: "Code",
                unique: true,
                filter: "\"IsDeleted\" = FALSE");

            migrationBuilder.CreateIndex(
                name: "IX_TimeZones_CountryCode",
                schema: "masterdata",
                table: "TimeZones",
                column: "CountryCode");

            migrationBuilder.CreateIndex(
                name: "IX_TimeZones_IsActive",
                schema: "masterdata",
                table: "TimeZones",
                column: "IsActive");

            migrationBuilder.CreateIndex(
                name: "IX_TimeZones_ReferenceId",
                schema: "masterdata",
                table: "TimeZones",
                column: "ReferenceId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TimeZones",
                schema: "masterdata");
        }
    }
}
