using Clinora.Entities.Clinical;
using Clinora.Entities.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinora.DataAccess.Configurations;

/// <summary>Table-per-hierarchy mapping of consultations and therapy plans.</summary>
internal sealed class ClinicalRecordConfiguration : BaseEntityConfiguration<ClinicalRecord>
{
    private const string Discriminator = "record_type";
    private const string Consultation = "Consultation";
    private const string TherapyPlan = "TherapyPlan";

    protected override void ConfigureEntity(EntityTypeBuilder<ClinicalRecord> builder)
    {
        builder.ToTable("treatments", table =>
        {
            table.HasEnumCheck<ClinicalRecord, TreatmentStatus>("treatments", "status");
            table.HasCheckConstraint(
                "ck_treatments_subtype_columns",
                $"({Discriminator} = '{TherapyPlan}' AND planned_session_count IS NOT NULL " +
                $"AND planned_session_count BETWEEN 1 AND {MultiSessionTherapyPlan.MaxSessionCount} AND follow_up_date IS NULL) " +
                $"OR ({Discriminator} = '{Consultation}' AND planned_session_count IS NULL AND therapy_goal IS NULL)");
        });

        builder.HasDiscriminator<string>(Discriminator)
            .HasValue<OutpatientConsultation>(Consultation)
            .HasValue<MultiSessionTherapyPlan>(TherapyPlan);
        builder.Property<string>(Discriminator).HasMaxLength(20);

        builder.Property(r => r.StatusReason).HasMaxLength(300);
        builder.Property(r => r.ChiefComplaint).HasMaxLength(500);
        builder.Property(r => r.DiagnosisCode).HasMaxLength(10);
        builder.Property(r => r.DiagnosisName).HasMaxLength(200);

        builder.ComplexProperty(r => r.ExaminationFindings, findings =>
        {
            findings.ToJson("examination_findings");
            findings.ComplexProperty(f => f.Vitals);
            findings.ComplexCollection(f => f.Items);
            findings.ComplexProperty(f => f.Cardiology);
            findings.ComplexProperty(f => f.Dental, dental => dental.ComplexCollection(d => d.Teeth));
            findings.ComplexProperty(f => f.Physiotherapy, physio => physio.ComplexCollection(p => p.RangeOfMotion));
        });

        builder.HasIndex(r => new { r.PatientId, r.CreatedAt });
        builder.HasIndex(r => new { r.DoctorId, r.Status });
        builder.HasIndex(r => new { r.DepartmentId, r.CreatedAt });
        builder.HasIndex(r => r.AppointmentId).IsUnique().HasFilter(NotDeleted);

        builder.HasOne(r => r.Patient).WithMany(p => p.ClinicalRecords)
            .HasForeignKey(r => r.PatientId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(r => r.Doctor).WithMany()
            .HasForeignKey(r => r.DoctorId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(r => r.Department).WithMany()
            .HasForeignKey(r => r.DepartmentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(r => r.Appointment).WithMany()
            .HasForeignKey(r => r.AppointmentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(r => r.Prescriptions).WithOne(p => p.Treatment)
            .HasForeignKey(p => p.TreatmentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(r => r.LabOrders).WithOne(o => o.Treatment)
            .HasForeignKey(o => o.TreatmentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(r => r.ImagingOrders).WithOne(o => o.Treatment)
            .HasForeignKey(o => o.TreatmentId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class MultiSessionTherapyPlanConfiguration : IEntityTypeConfiguration<MultiSessionTherapyPlan>
{
    public void Configure(EntityTypeBuilder<MultiSessionTherapyPlan> builder)
    {
        builder.Property(p => p.TherapyGoal).HasMaxLength(500);
        builder.HasMany(p => p.Sessions).WithOne(s => s.Plan)
            .HasForeignKey(s => s.TreatmentId).OnDelete(DeleteBehavior.Restrict);
    }
}
