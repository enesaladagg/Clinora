using Clinora.Entities.Clinical;
using Clinora.Entities.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinora.DataAccess.Configurations;

internal sealed class ImagingOrderConfiguration : BaseEntityConfiguration<ImagingOrder>
{
    protected override void ConfigureEntity(EntityTypeBuilder<ImagingOrder> builder)
    {
        builder.ToTable("imaging_orders", table =>
        {
            table.HasEnumCheck<ImagingOrder, ImagingModality>("imaging_orders", "modality");
            table.HasEnumCheck<ImagingOrder, ImagingSide>("imaging_orders", "side");
            table.HasEnumCheck<ImagingOrder, ImagingStatus>("imaging_orders", "status");
        });

        builder.Property(o => o.BodyPart).HasMaxLength(60).IsRequired();
        builder.Property(o => o.Question).HasMaxLength(500).IsRequired();
        builder.Property(o => o.RiskReason).HasMaxLength(500);
        builder.Property(o => o.Facility).HasMaxLength(120);
        builder.Property(o => o.ReportedBy).HasMaxLength(120);
        builder.Property(o => o.Technique).HasMaxLength(500);
        builder.Property(o => o.Findings).HasMaxLength(4000);
        builder.Property(o => o.Conclusion).HasMaxLength(2000);

        builder.HasIndex(o => new { o.TreatmentId, o.OrderedAt });

        builder.HasMany(o => o.Images).WithOne(i => i.ImagingOrder)
            .HasForeignKey(i => i.ImagingOrderId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class ImagingImageConfiguration : BaseEntityConfiguration<ImagingImage>
{
    protected override void ConfigureEntity(EntityTypeBuilder<ImagingImage> builder)
    {
        builder.ToTable("imaging_images");

        builder.Property(i => i.FileName).HasMaxLength(200).IsRequired();
        builder.Property(i => i.Content).IsRequired();
    }
}
