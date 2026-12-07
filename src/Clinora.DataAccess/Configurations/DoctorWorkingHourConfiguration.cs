using Clinora.Entities.Organization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinora.DataAccess.Configurations;

internal sealed class DoctorWorkingHourConfiguration : BaseEntityConfiguration<DoctorWorkingHour>
{
    protected override void ConfigureEntity(EntityTypeBuilder<DoctorWorkingHour> builder)
    {
        builder.ToTable("doctor_working_hours", table =>
        {
            table.HasCheckConstraint("ck_doctor_working_hours_range", "end_time > start_time");
            table.HasCheckConstraint("ck_doctor_working_hours_day", "day_of_week BETWEEN 0 AND 6");
        });

        builder.Property(h => h.DayOfWeek).HasConversion<short>();

        builder.HasIndex(h => new { h.DoctorId, h.DayOfWeek, h.StartTime }).IsUnique().HasFilter(NotDeleted);

        builder.HasOne(h => h.Doctor).WithMany(d => d.WorkingHours)
            .HasForeignKey(h => h.DoctorId).OnDelete(DeleteBehavior.Restrict);
    }
}
