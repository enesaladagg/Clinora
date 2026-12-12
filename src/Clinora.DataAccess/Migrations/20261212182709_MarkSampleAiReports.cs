using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clinora.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class MarkSampleAiReports : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // The demo data's three hand-written reports are labelled as examples: no engine produced them.
            // Real offline answers always belong to a record, the examples never do.
            migrationBuilder.Sql(
                "UPDATE ai_analysis_reports SET model_id = 'ornek-veri' " +
                "WHERE model_id = 'offline-rules-v1' AND treatment_id IS NULL AND latency_ms = 5 AND created_by IS NULL;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("UPDATE ai_analysis_reports SET model_id = 'offline-rules-v1' WHERE model_id = 'ornek-veri';");
        }
    }
}
