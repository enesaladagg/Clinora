using Clinora.Entities.People;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinora.DataAccess.Configurations;

internal sealed class DoctorConfiguration : PersonConfiguration<Doctor>
{
    protected override string TableName => "doctors";

    protected override void ConfigurePerson(EntityTypeBuilder<Doctor> builder)
    {
        builder.Property(d => d.Title).HasMaxLength(30).IsRequired();
        builder.Property(d => d.DiplomaNumber).HasMaxLength(30).IsRequired();
        builder.HasIndex(d => d.DiplomaNumber).IsUnique().HasFilter(NotDeleted);

        builder.HasOne(d => d.Department).WithMany(d => d.Doctors)
            .HasForeignKey(d => d.DepartmentId).OnDelete(DeleteBehavior.Restrict);
    }
}
