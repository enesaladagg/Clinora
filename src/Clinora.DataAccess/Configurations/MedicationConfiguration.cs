using Clinora.Entities.Enums;
using Clinora.Entities.Medical;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinora.DataAccess.Configurations;

internal sealed class MedicationConfiguration : BaseEntityConfiguration<Medication>
{
    protected override void ConfigureEntity(EntityTypeBuilder<Medication> builder)
    {
        builder.ToTable("medications", table =>
        {
            table.HasEnumCheck<Medication, DrugClass>("medications", "drug_class");
            table.HasEnumCheck<Medication, MedicationForm>("medications", "form");
        });

        builder.Property(m => m.TradeName).HasMaxLength(120).IsRequired();
        builder.Property(m => m.ActiveIngredient).HasMaxLength(120).IsRequired();
        builder.Property(m => m.AtcCode).HasMaxLength(10).IsRequired();

        builder.HasIndex(m => new { m.TradeName, m.Form }).IsUnique().HasFilter(NotDeleted);
        builder.HasIndex(m => m.AtcCode);
    }
}
