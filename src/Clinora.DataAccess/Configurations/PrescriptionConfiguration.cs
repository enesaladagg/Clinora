using Clinora.DataAccess.Context;
using Clinora.Entities.Clinical;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinora.DataAccess.Configurations;

internal sealed class PrescriptionConfiguration : BaseEntityConfiguration<Prescription>
{
    protected override void ConfigureEntity(EntityTypeBuilder<Prescription> builder)
    {
        builder.ToTable("prescriptions");

        builder.Property(p => p.PrescriptionNumber)
            .HasMaxLength(20)
            .HasDefaultValueSql(
                $"'R-' || to_char(now(), 'YYYY') || '-' || to_char(nextval('{ClinicDbContext.PrescriptionNumberSequence}'), 'FM000000')")
            .HasSentinel(string.Empty)
            .ValueGeneratedOnAdd();
        builder.Property(p => p.Notes).HasMaxLength(500);
        builder.Property(p => p.RiskAcknowledgementReason).HasMaxLength(500);

        // Not partial: a prescription number is never reused.
        builder.HasIndex(p => p.PrescriptionNumber).IsUnique();
        builder.HasIndex(p => p.TreatmentId);

        builder.HasMany(p => p.Items).WithOne(i => i.Prescription)
            .HasForeignKey(i => i.PrescriptionId).OnDelete(DeleteBehavior.Restrict);
    }
}
