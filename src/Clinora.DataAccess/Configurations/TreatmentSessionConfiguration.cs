using Clinora.Entities.Clinical;
using Clinora.Entities.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinora.DataAccess.Configurations;

internal sealed class TreatmentSessionConfiguration : BaseEntityConfiguration<TreatmentSession>
{
    protected override void ConfigureEntity(EntityTypeBuilder<TreatmentSession> builder)
    {
        builder.ToTable("treatment_sessions", table =>
        {
            table.HasEnumCheck<TreatmentSession, SessionStatus>("treatment_sessions", "status");
            table.HasCheckConstraint("ck_treatment_sessions_pain", "pain_score BETWEEN 0 AND 10");
            table.HasCheckConstraint("ck_treatment_sessions_sequence", "sequence_no >= 1");
        });

        builder.Property(s => s.StatusReason).HasMaxLength(300);
        builder.Property(s => s.RiskAcknowledgementReason).HasMaxLength(300);
        builder.Property(s => s.ProcedureName).HasMaxLength(150).IsRequired();

        builder.HasIndex(s => new { s.TreatmentId, s.SequenceNo }).IsUnique().HasFilter(NotDeleted);
        builder.HasIndex(s => s.AppointmentId).IsUnique().HasFilter(NotDeleted);

        builder.HasOne(s => s.Appointment).WithMany()
            .HasForeignKey(s => s.AppointmentId).OnDelete(DeleteBehavior.Restrict);
    }
}
