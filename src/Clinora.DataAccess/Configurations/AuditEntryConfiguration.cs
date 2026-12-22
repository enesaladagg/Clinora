using Clinora.Entities.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinora.DataAccess.Configurations;

internal sealed class AuditEntryConfiguration : BaseEntityConfiguration<AuditEntry>
{
    protected override void ConfigureEntity(EntityTypeBuilder<AuditEntry> builder)
    {
        builder.ToTable("audit_entries");
        builder.Property(a => a.Subject).HasMaxLength(60);
        builder.Property(a => a.Detail).HasMaxLength(AuditEntry.DetailLength);
        builder.HasIndex(a => a.CreatedAt);
        builder.HasIndex(a => new { a.SubjectId, a.CreatedBy, a.CreatedAt });
    }
}
