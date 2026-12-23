using Clinora.Entities.Clinical;
using Clinora.Entities.Enums;
using Clinora.Entities.Medical;
using Clinora.Entities.Organization;
using Clinora.Entities.People;
using Clinora.Entities.Scheduling;
using Clinora.Entities.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace Clinora.DataAccess.Context;

public sealed class ClinicDbContext : DbContext
{
    internal const string PatientProtocolSequence = "patient_protocol_seq";
    internal const string PrescriptionNumberSequence = "prescription_number_seq";

    public ClinicDbContext(DbContextOptions<ClinicDbContext> options)
        : base(options)
    {
        // Cascades must run after the soft delete interceptor has rewritten deletions.
        ChangeTracker.CascadeDeleteTiming = CascadeTiming.OnSaveChanges;
        ChangeTracker.DeleteOrphansTiming = CascadeTiming.OnSaveChanges;
    }

    public DbSet<Department> Departments => Set<Department>();

    public DbSet<Doctor> Doctors => Set<Doctor>();

    public DbSet<DoctorWorkingHour> DoctorWorkingHours => Set<DoctorWorkingHour>();

    public DbSet<ClinicStaff> ClinicStaff => Set<ClinicStaff>();

    public DbSet<UserAccount> UserAccounts => Set<UserAccount>();

    public DbSet<Patient> Patients => Set<Patient>();

    public DbSet<PatientAllergy> PatientAllergies => Set<PatientAllergy>();

    public DbSet<PatientChronicCondition> PatientChronicConditions => Set<PatientChronicCondition>();

    public DbSet<PatientMedication> PatientMedications => Set<PatientMedication>();

    public DbSet<Medication> Medications => Set<Medication>();

    public DbSet<Appointment> Appointments => Set<Appointment>();

    public DbSet<ClinicalRecord> Treatments => Set<ClinicalRecord>();

    public DbSet<TreatmentSession> TreatmentSessions => Set<TreatmentSession>();

    public DbSet<Prescription> Prescriptions => Set<Prescription>();

    public DbSet<PrescriptionItem> PrescriptionItems => Set<PrescriptionItem>();

    public DbSet<LabOrder> LabOrders => Set<LabOrder>();

    public DbSet<LabResult> LabResults => Set<LabResult>();

    public DbSet<ImagingOrder> ImagingOrders => Set<ImagingOrder>();

    public DbSet<ImagingImage> ImagingImages => Set<ImagingImage>();

    public DbSet<AiAnalysisReport> AiAnalysisReports => Set<AiAnalysisReport>();

    public DbSet<AuditEntry> AuditEntries => Set<AuditEntry>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        StoreAsText<Gender>(configurationBuilder);
        StoreAsText<BloodType>(configurationBuilder);
        StoreAsText<StaffPosition>(configurationBuilder);
        StoreAsText<UserRole>(configurationBuilder);
        StoreAsText<AllergySeverity>(configurationBuilder);
        StoreAsText<MedicationForm>(configurationBuilder);
        StoreAsText<DrugClass>(configurationBuilder);
        StoreAsText<AppointmentStatus>(configurationBuilder);
        StoreAsText<AppointmentType>(configurationBuilder);
        StoreAsText<TreatmentStatus>(configurationBuilder);
        StoreAsText<SessionStatus>(configurationBuilder);
        StoreAsText<LabOrderStatus>(configurationBuilder);
        StoreAsText<ImagingModality>(configurationBuilder);
        StoreAsText<ImagingSide>(configurationBuilder);
        StoreAsText<ImagingStatus>(configurationBuilder);
        StoreAsText<ExaminationSpecialty>(configurationBuilder);
        StoreAsText<AiAnalysisType>(configurationBuilder);
        StoreAsText<AiProviderKind>(configurationBuilder);
        StoreAsText<RiskSeverity>(configurationBuilder);
        StoreAsText<RiskCategory>(configurationBuilder);
        StoreAsText<FindingSource>(configurationBuilder);
        StoreAsText<TestCategory>(configurationBuilder);
        StoreAsText<AuditAction>(configurationBuilder);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasPostgresExtension("btree_gist");
        modelBuilder.HasPostgresExtension("pg_trgm");
        modelBuilder.HasSequence<long>(PatientProtocolSequence);
        modelBuilder.HasSequence<long>(PrescriptionNumberSequence);

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ClinicDbContext).Assembly);

        modelBuilder.ApplySoftDeleteFilters();
        modelBuilder.ApplySnakeCaseNames();
    }

    private static void StoreAsText<TEnum>(ModelConfigurationBuilder builder)
        where TEnum : struct, Enum
        => builder.Properties<TEnum>().HaveConversion<string>().HaveMaxLength(30);
}
