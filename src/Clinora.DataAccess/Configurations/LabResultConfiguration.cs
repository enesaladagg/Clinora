using Clinora.Entities.Clinical;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinora.DataAccess.Configurations;

internal sealed class LabResultConfiguration : BaseEntityConfiguration<LabResult>
{
    protected override void ConfigureEntity(EntityTypeBuilder<LabResult> builder)
    {
        builder.ToTable("lab_results", table => table.HasCheckConstraint("ck_lab_results_value", "value >= 0"));

        builder.Property(r => r.TestCode).HasMaxLength(10).IsRequired();
        builder.Property(r => r.TestName).HasMaxLength(60).IsRequired();
        builder.Property(r => r.Unit).HasMaxLength(20).IsRequired();
        builder.Property(r => r.Value).HasPrecision(10, 2);
        builder.Property(r => r.ReferenceLow).HasPrecision(10, 2);
        builder.Property(r => r.ReferenceHigh).HasPrecision(10, 2);

        builder.HasIndex(r => new { r.LabOrderId, r.TestCode }).IsUnique().HasFilter(NotDeleted);
    }
}
