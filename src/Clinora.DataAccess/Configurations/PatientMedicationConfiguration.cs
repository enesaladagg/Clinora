using Clinora.Entities.Medical;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinora.DataAccess.Configurations;

internal sealed class PatientMedicationConfiguration : BaseEntityConfiguration<PatientMedication>
{
    protected override void ConfigureEntity(EntityTypeBuilder<PatientMedication> builder)
    {
        builder.ToTable("patient_medications", table => table.HasCheckConstraint(
            "ck_patient_medications_name", "medication_id IS NOT NULL OR free_text_name IS NOT NULL"));

        builder.Property(m => m.FreeTextName).HasMaxLength(120);
        builder.Property(m => m.Dosage).HasMaxLength(60);

        builder.HasIndex(m => m.PatientId);

        builder.HasOne(m => m.Medication).WithMany()
            .HasForeignKey(m => m.MedicationId).OnDelete(DeleteBehavior.Restrict);
    }
}
