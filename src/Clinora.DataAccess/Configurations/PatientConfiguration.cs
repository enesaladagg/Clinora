using Clinora.DataAccess.Context;
using Clinora.Entities.Enums;
using Clinora.Entities.People;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinora.DataAccess.Configurations;

internal sealed class PatientConfiguration : PersonConfiguration<Patient>
{
    protected override string TableName => "patients";

    protected override void ConfigurePerson(EntityTypeBuilder<Patient> builder)
    {
        builder.ToTable(table => table.HasEnumCheck<Patient, BloodType>(TableName, "blood_type"));

        builder.Property(p => p.ProtocolNumber)
            .HasMaxLength(20)
            .HasDefaultValueSql(
                $"'H-' || to_char(now(), 'YYYY') || '-' || to_char(nextval('{ClinicDbContext.PatientProtocolSequence}'), 'FM000000')")
            .HasSentinel(string.Empty)
            .ValueGeneratedOnAdd();
        builder.Property(p => p.Address).HasMaxLength(300);
        builder.Property(p => p.EmergencyContactName).HasMaxLength(120);
        builder.Property(p => p.EmergencyContactPhone).HasMaxLength(20);

        // Not partial: a protocol number is never reused.
        builder.HasIndex(p => p.ProtocolNumber).IsUnique();

        builder.HasMany(p => p.Allergies).WithOne(a => a.Patient)
            .HasForeignKey(a => a.PatientId).OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(p => p.ChronicConditions).WithOne(c => c.Patient)
            .HasForeignKey(c => c.PatientId).OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(p => p.Medications).WithOne(m => m.Patient)
            .HasForeignKey(m => m.PatientId).OnDelete(DeleteBehavior.Restrict);
    }
}
