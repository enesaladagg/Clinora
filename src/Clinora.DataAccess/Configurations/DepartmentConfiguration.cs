using Clinora.Entities.Organization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinora.DataAccess.Configurations;

internal sealed class DepartmentConfiguration : BaseEntityConfiguration<Department>
{
    protected override void ConfigureEntity(EntityTypeBuilder<Department> builder)
    {
        builder.ToTable("departments", table => table.HasCheckConstraint(
            "ck_departments_appointment_minutes", "default_appointment_minutes BETWEEN 5 AND 240"));

        builder.Property(d => d.Code).HasMaxLength(10).IsRequired();
        builder.Property(d => d.Name).HasMaxLength(100).IsRequired();

        builder.HasIndex(d => d.Code).IsUnique().HasFilter(NotDeleted);
        builder.HasIndex(d => d.Name).IsUnique().HasFilter(NotDeleted);
    }
}
