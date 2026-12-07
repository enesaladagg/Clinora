using Clinora.Entities.Enums;
using Clinora.Entities.Scheduling;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinora.DataAccess.Configurations;

/// <summary>The overlap exclusion constraints live in the migration; EF cannot model them.</summary>
internal sealed class AppointmentConfiguration : BaseEntityConfiguration<Appointment>
{
    protected override void ConfigureEntity(EntityTypeBuilder<Appointment> builder)
    {
        builder.ToTable("appointments", table =>
        {
            table.HasEnumCheck<Appointment, AppointmentStatus>("appointments", "status");
            table.HasEnumCheck<Appointment, AppointmentType>("appointments", "type");
            table.HasCheckConstraint("ck_appointments_range", "end_at > start_at");
        });

        builder.Property(a => a.Reason).HasMaxLength(300);
        builder.Property(a => a.CancellationReason).HasMaxLength(300);

        builder.HasIndex(a => new { a.DoctorId, a.StartAt });
        builder.HasIndex(a => new { a.DoctorId, a.StartAt, a.EndAt })
            .IsUnique()
            .HasFilter($"{NotDeleted} AND status NOT IN ('Cancelled', 'NoShow')");
        builder.HasIndex(a => new { a.PatientId, a.StartAt });
        builder.HasIndex(a => new { a.Status, a.StartAt });

        builder.HasOne(a => a.Patient).WithMany(p => p.Appointments)
            .HasForeignKey(a => a.PatientId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(a => a.Doctor).WithMany(d => d.Appointments)
            .HasForeignKey(a => a.DoctorId).OnDelete(DeleteBehavior.Restrict);
    }
}
