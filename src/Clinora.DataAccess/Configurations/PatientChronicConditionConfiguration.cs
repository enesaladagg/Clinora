using Clinora.Entities.Medical;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinora.DataAccess.Configurations;

internal sealed class PatientChronicConditionConfiguration : BaseEntityConfiguration<PatientChronicCondition>
{
    protected override void ConfigureEntity(EntityTypeBuilder<PatientChronicCondition> builder)
    {
        builder.ToTable("patient_chronic_conditions");

        builder.Property(c => c.Icd10Code).HasMaxLength(10).IsRequired();
        builder.Property(c => c.Name).HasMaxLength(150).IsRequired();

        builder.HasIndex(c => new { c.PatientId, c.Icd10Code }).IsUnique().HasFilter(NotDeleted);
    }
}
