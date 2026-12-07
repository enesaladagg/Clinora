using Clinora.Entities.Clinical;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinora.DataAccess.Configurations;

internal sealed class PrescriptionItemConfiguration : BaseEntityConfiguration<PrescriptionItem>
{
    protected override void ConfigureEntity(EntityTypeBuilder<PrescriptionItem> builder)
    {
        builder.ToTable("prescription_items", table => table.HasCheckConstraint(
            "ck_prescription_items_duration", "duration_days BETWEEN 1 AND 365"));

        builder.Property(i => i.Dose).HasMaxLength(60).IsRequired();
        builder.Property(i => i.Frequency).HasMaxLength(60).IsRequired();
        builder.Property(i => i.Instructions).HasMaxLength(300);

        builder.HasIndex(i => i.PrescriptionId);

        builder.HasOne(i => i.Medication).WithMany()
            .HasForeignKey(i => i.MedicationId).OnDelete(DeleteBehavior.Restrict);
    }
}
