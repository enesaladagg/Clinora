using Clinora.Entities.Clinical;
using Clinora.Entities.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinora.DataAccess.Configurations;

internal sealed class LabOrderConfiguration : BaseEntityConfiguration<LabOrder>
{
    protected override void ConfigureEntity(EntityTypeBuilder<LabOrder> builder)
    {
        builder.ToTable("lab_orders", table => table.HasEnumCheck<LabOrder, LabOrderStatus>("lab_orders", "status"));

        builder.Property(o => o.Notes).HasMaxLength(300);

        builder.HasIndex(o => new { o.TreatmentId, o.OrderedAt });

        builder.HasMany(o => o.Results).WithOne(r => r.LabOrder)
            .HasForeignKey(r => r.LabOrderId).OnDelete(DeleteBehavior.Restrict);
    }
}
