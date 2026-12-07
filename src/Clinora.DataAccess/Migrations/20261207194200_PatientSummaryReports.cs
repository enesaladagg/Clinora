using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clinora.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class PatientSummaryReports : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_ai_analysis_reports_analysis_type",
                table: "ai_analysis_reports");

            migrationBuilder.DropCheckConstraint(
                name: "ck_ai_analysis_reports_payload",
                table: "ai_analysis_reports");

            migrationBuilder.AddColumn<string>(
                name: "summary_payload",
                table: "ai_analysis_reports",
                type: "jsonb",
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "ck_ai_analysis_reports_analysis_type",
                table: "ai_analysis_reports",
                sql: "analysis_type IN ('Anamnesis', 'RiskGuard', 'PostCare', 'Summary')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_ai_analysis_reports_payload",
                table: "ai_analysis_reports",
                sql: "num_nonnulls(anamnesis_payload, risk_payload, post_care_payload, summary_payload) = 1 AND ((analysis_type = 'Anamnesis' AND anamnesis_payload IS NOT NULL) OR (analysis_type = 'RiskGuard' AND risk_payload IS NOT NULL) OR (analysis_type = 'PostCare' AND post_care_payload IS NOT NULL) OR (analysis_type = 'Summary' AND summary_payload IS NOT NULL))");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_ai_analysis_reports_analysis_type",
                table: "ai_analysis_reports");

            migrationBuilder.DropCheckConstraint(
                name: "ck_ai_analysis_reports_payload",
                table: "ai_analysis_reports");

            migrationBuilder.DropColumn(
                name: "summary_payload",
                table: "ai_analysis_reports");

            migrationBuilder.AddCheckConstraint(
                name: "ck_ai_analysis_reports_analysis_type",
                table: "ai_analysis_reports",
                sql: "analysis_type IN ('Anamnesis', 'RiskGuard', 'PostCare')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_ai_analysis_reports_payload",
                table: "ai_analysis_reports",
                sql: "num_nonnulls(anamnesis_payload, risk_payload, post_care_payload) = 1 AND ((analysis_type = 'Anamnesis' AND anamnesis_payload IS NOT NULL) OR (analysis_type = 'RiskGuard' AND risk_payload IS NOT NULL) OR (analysis_type = 'PostCare' AND post_care_payload IS NOT NULL))");
        }
    }
}
