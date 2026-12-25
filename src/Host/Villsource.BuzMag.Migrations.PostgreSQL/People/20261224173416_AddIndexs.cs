using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Villsource.BuzMag.Migrations.PostgreSQL.People
{
    /// <inheritdoc />
    public partial class AddIndexs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_WorkRelationshipPeriods_SourceTransactionId",
                schema: "people",
                table: "WorkRelationshipPeriods",
                column: "SourceTransactionId",
                filter: "\"SourceTransactionId\" IS NOT NULL AND \"IsDeleted\" = FALSE");

            migrationBuilder.CreateIndex(
                name: "IX_WorkforceTransactions_LegalEntityRefId_RecordedOnUtc",
                schema: "people",
                table: "WorkforceTransactions",
                columns: new[] { "LegalEntityRefId", "RecordedOnUtc" },
                filter: "\"LegalEntityRefId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_WorkforceTransactions_PersonRefId_EffectiveDateUtc_Recorded~",
                schema: "people",
                table: "WorkforceTransactions",
                columns: new[] { "PersonRefId", "EffectiveDateUtc", "RecordedOnUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_WorkforceTransactions_RecordedOnUtc",
                schema: "people",
                table: "WorkforceTransactions",
                column: "RecordedOnUtc");

            migrationBuilder.CreateIndex(
                name: "IX_WorkforceTransactions_WorkRelationshipRefId_RecordedOnUtc",
                schema: "people",
                table: "WorkforceTransactions",
                columns: new[] { "WorkRelationshipRefId", "RecordedOnUtc" },
                filter: "\"WorkRelationshipRefId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_PositionAssignments_SourceTransactionId",
                schema: "people",
                table: "PositionAssignments",
                column: "SourceTransactionId",
                filter: "\"SourceTransactionId\" IS NOT NULL AND \"IsDeleted\" = FALSE");

            migrationBuilder.CreateIndex(
                name: "IX_Persons_IsActive_InternationalLastName_InternationalFirstNa~",
                schema: "people",
                table: "Persons",
                columns: new[] { "IsActive", "InternationalLastName", "InternationalFirstName" },
                filter: "\"IsDeleted\" = FALSE");

            migrationBuilder.CreateIndex(
                name: "IX_PersonNameHistories_SourceTransactionId",
                schema: "people",
                table: "PersonNameHistories",
                column: "SourceTransactionId",
                filter: "\"SourceTransactionId\" IS NOT NULL AND \"IsDeleted\" = FALSE");

            migrationBuilder.CreateIndex(
                name: "IX_CostAllocationSchedules_SourceTransactionId",
                schema: "people",
                table: "CostAllocationSchedules",
                column: "SourceTransactionId",
                filter: "\"SourceTransactionId\" IS NOT NULL AND \"IsDeleted\" = FALSE");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_WorkRelationshipPeriods_SourceTransactionId",
                schema: "people",
                table: "WorkRelationshipPeriods");

            migrationBuilder.DropIndex(
                name: "IX_WorkforceTransactions_LegalEntityRefId_RecordedOnUtc",
                schema: "people",
                table: "WorkforceTransactions");

            migrationBuilder.DropIndex(
                name: "IX_WorkforceTransactions_PersonRefId_EffectiveDateUtc_Recorded~",
                schema: "people",
                table: "WorkforceTransactions");

            migrationBuilder.DropIndex(
                name: "IX_WorkforceTransactions_RecordedOnUtc",
                schema: "people",
                table: "WorkforceTransactions");

            migrationBuilder.DropIndex(
                name: "IX_WorkforceTransactions_WorkRelationshipRefId_RecordedOnUtc",
                schema: "people",
                table: "WorkforceTransactions");

            migrationBuilder.DropIndex(
                name: "IX_PositionAssignments_SourceTransactionId",
                schema: "people",
                table: "PositionAssignments");

            migrationBuilder.DropIndex(
                name: "IX_Persons_IsActive_InternationalLastName_InternationalFirstNa~",
                schema: "people",
                table: "Persons");

            migrationBuilder.DropIndex(
                name: "IX_PersonNameHistories_SourceTransactionId",
                schema: "people",
                table: "PersonNameHistories");

            migrationBuilder.DropIndex(
                name: "IX_CostAllocationSchedules_SourceTransactionId",
                schema: "people",
                table: "CostAllocationSchedules");
        }
    }
}
