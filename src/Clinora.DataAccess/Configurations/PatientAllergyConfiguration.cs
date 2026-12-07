using Clinora.Entities.Enums;
using Clinora.Entities.Medical;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinora.DataAccess.Configurations;

internal sealed class PatientAllergyConfiguration : BaseEntityConfiguration<PatientAllergy>
{
    protected override void ConfigureEntity(EntityTypeBuilder<PatientAllergy> builder)
    {
        builder.ToTable("patient_allergies", table =>
            table.HasEnumCheck<PatientAllergy, AllergySeverity>("patient_allergies", "severity"));

        builder.Property(a => a.AllergenCode).HasMaxLength(40).IsRequired();
        builder.Property(a => a.AllergenName).HasMaxLength(100).IsRequired();
        builder.Property(a => a.Reaction).HasMaxLength(200);

        builder.HasIndex(a => new { a.PatientId, a.AllergenCode }).IsUnique().HasFilter(NotDeleted);
    }
}
