using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clinora.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class SessionRiskAcknowledgement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "risk_acknowledgement_reason",
                table: "treatment_sessions",
                type: "character varying(300)",
                maxLength: 300,
                nullable: true);

            // Reasons written before this change lived in the appointment note: move them to the session.
            migrationBuilder.Sql("""
                UPDATE treatment_sessions s
                SET risk_acknowledgement_reason = left(substring(a.reason from ' - risk onayı: (.*)$'), 300)
                FROM appointments a
                WHERE s.appointment_id = a.id AND a.reason LIKE '% - risk onayı: %';

                UPDATE appointments
                SET reason = split_part(reason, ' - risk onayı: ', 1)
                WHERE reason LIKE '% - risk onayı: %';
                """);
        }

        /// <inheritdoc />
        protected override void Down
(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "risk_acknowledgement_reason",
                table: "treatment_sessions");
        }
    }
}
