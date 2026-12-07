using Clinora.Entities.Clinical;
using Clinora.Entities.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinora.DataAccess.Configurations;

internal sealed class AiAnalysisReportConfiguration : BaseEntityConfiguration<AiAnalysisReport>
{
    protected override void ConfigureEntity(EntityTypeBuilder<AiAnalysisReport> builder)
    {
        builder.ToTable("ai_analysis_reports", table =>
        {
            table.HasEnumCheck<AiAnalysisReport, AiAnalysisType>("ai_analysis_reports", "analysis_type");
            table.HasEnumCheck<AiAnalysisReport, AiProviderKind>("ai_analysis_reports", "provider");
            table.HasCheckConstraint(
                "ck_ai_analysis_reports_payload",
                "num_nonnulls(anamnesis_payload, risk_payload, post_care_payload, summary_payload) = 1 AND (" +
                "(analysis_type = 'Anamnesis' AND anamnesis_payload IS NOT NULL) OR " +
                "(analysis_type = 'RiskGuard' AND risk_payload IS NOT NULL) OR " +
                "(analysis_type = 'PostCare' AND post_care_payload IS NOT NULL) OR " +
                "(analysis_type = 'Summary' AND summary_payload IS NOT NULL))");
        });

        builder.Property(r => r.ModelId).HasMaxLength(60).IsRequired();
        builder.Property(r => r.FallbackTrail).HasMaxLength(500);
        builder.Property(r => r.InputHash).HasMaxLength(64).IsFixedLength().IsRequired();

        builder.ComplexProperty(r => r.AnamnesisPayload, payload =>
        {
            payload.ToJson("anamnesis_payload");
            payload.ComplexCollection(p => p.RecommendedTests);
        });
        builder.ComplexProperty(r => r.RiskPayload, payload =>
        {
            payload.ToJson("risk_payload");
            payload.ComplexCollection(p => p.Findings);
        });
        builder.ComplexProperty(r => r.PostCarePayload, payload =>
        {
            payload.ToJson("post_care_payload");
            payload.ComplexCollection(p => p.FollowUpTimeline);
        });

        builder.ComplexProperty(r => r.SummaryPayload, payload => payload.ToJson("summary_payload"));

        builder.HasIndex(r => new { r.PatientId, r.CreatedAt });
        builder.HasIndex(r => r.TreatmentId);

        builder.HasOne(r => r.Patient).WithMany()
            .HasForeignKey(r => r.PatientId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(r => r.Treatment).WithMany()
            .HasForeignKey(r => r.TreatmentId).OnDelete(DeleteBehavior.Restrict);
    }
}
