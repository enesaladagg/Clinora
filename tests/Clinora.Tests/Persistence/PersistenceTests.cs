using Clinora.DataAccess;
using Clinora.DataAccess.Seed;
using Clinora.Entities.Clinical;
using Clinora.Entities.Enums;
using Clinora.Entities.Exceptions;
using Clinora.Entities.Json;
using Clinora.Entities.Medical;
using Clinora.Entities.People;
using Clinora.Entities.Scheduling;
using Clinora.Entities.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Clinora.Tests.Persistence;

public sealed class PersistenceTests : IClassFixture<PostgresFixture>
{
    private readonly PostgresFixture _database;

    public PersistenceTests(PostgresFixture database) => _database = database;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Seed_fills_an_empty_database_exactly_once()
    {
        await _database.Services.GetRequiredService<IDatabaseInitializer>().InitializeAsync(cancellationToken: Ct);

        await using var context = await _database.CreateContextAsync(Ct);
        Assert.Equal(5, await context.Departments.CountAsync(Ct));
        Assert.Equal(8, await context.Doctors.CountAsync(Ct));
        Assert.Equal(4, await context.ClinicStaff.CountAsync(Ct));
        Assert.Equal(6, await context.UserAccounts.CountAsync(Ct));
        Assert.True(await context.Patients.CountAsync(Ct) >= 40);
        Assert.True(await context.Medications.CountAsync(Ct) >= 60);
        Assert.InRange(await context.Appointments.CountAsync(Ct), 200, 500);
        Assert.True(await context.Treatments.OfType<MultiSessionTherapyPlan>().CountAsync(Ct) >= 12);
        Assert.True(await context.Treatments.OfType<OutpatientConsultation>().CountAsync(Ct) >= 50);
        Assert.True(await context.Prescriptions.CountAsync(Ct) > 0);

        var admin = await context.UserAccounts.SingleAsync(u => u.Username == SeedCredentials.AdminUsername, Ct);
        Assert.True(PasswordHasher.Verify(PostgresFixture.DemoPassword, admin.PasswordHash));
    }

    [Fact]
    public async Task Dynamic_data_is_stored_in_native_jsonb_columns()
    {
        await using var context = await _database.CreateContextAsync(Ct);

        var columns = await context.Database
            .SqlQuery<string>($"SELECT column_name AS \"Value\" FROM information_schema.columns WHERE data_type = 'jsonb'")
            .ToListAsync(Ct);
        Assert.Equal(
            ["anamnesis_payload", "examination_findings", "post_care_payload", "risk_payload", "summary_payload"],
            columns.Order(StringComparer.Ordinal));

        // camelCase keys and enum names, so the documents are readable and queryable with SQL.
        var specialties = await context.Database
            .SqlQuery<string>($"SELECT DISTINCT examination_findings->>'specialty' AS \"Value\" FROM treatments")
            .ToListAsync(Ct);
        Assert.Contains("Physiotherapy", specialties);

        var severity = await context.Database
            .SqlQuery<string>($"SELECT risk_payload->'findings'->0->>'severity' AS \"Value\" FROM ai_analysis_reports WHERE analysis_type = 'RiskGuard'")
            .ToListAsync(Ct);
        Assert.Contains("Critical", severity);
    }

    [Fact]
    public async Task Ai_payloads_round_trip()
    {
        await using var context = await _database.CreateContextAsync(Ct);

        var reports = await context.AiAnalysisReports.AsNoTracking().ToListAsync(Ct);

        var risk = reports.First(r => r.AnalysisType == AiAnalysisType.RiskGuard);
        Assert.Equal(RiskSeverity.Critical, risk.RiskPayload!.OverallSeverity);
        Assert.Equal(FindingSource.RuleEngine, Assert.Single(risk.RiskPayload.Findings).Source);
        Assert.Null(risk.AnamnesisPayload);
        Assert.Null(risk.PostCarePayload);

        var anamnesis = reports.First(r => r.AnalysisType == AiAnalysisType.Anamnesis);
        Assert.Equal(2, anamnesis.AnamnesisPayload!.ObjectiveFindings.Count);
        Assert.Equal(TestCategory.Other, Assert.Single(anamnesis.AnamnesisPayload.RecommendedTests).Category);

        var postCare = reports.First(r => r.AnalysisType == AiAnalysisType.PostCare);
        Assert.Equal(10, Assert.Single(postCare.PostCarePayload!.FollowUpTimeline).DayOffset);
    }

    [Fact]
    public async Task Examination_findings_round_trip_and_can_be_edited()
    {
        Guid id;
        await using (var work = await _database.UnitOfWork.CreateAsync(Ct))
        {
            var source = (await work.ClinicalRecords.ListAsync(cancellationToken: Ct))[0];
            var consultation = new OutpatientConsultation
            {
                PatientId = source.PatientId,
                DoctorId = source.DoctorId,
                DepartmentId = source.DepartmentId,
                ExaminationFindings = new ExaminationFindings
                {
                    Specialty = ExaminationSpecialty.Dental,
                    Dental = new DentalFindings
                    {
                        PanoramicXrayTaken = true,
                        Teeth = [new ToothRecord { FdiNumber = 11, Condition = "Kırık" }],
                    },
                },
            };
            work.ClinicalRecords.Add(consultation);
            await work.SaveChangesAsync(Ct);
            id = consultation.Id;
        }

        await using (var work = await _database.UnitOfWork.CreateAsync(Ct))
        {
            var record = await work.ClinicalRecords.GetByIdAsync(id, Ct);
            var findings = record!.ExaminationFindings!;
            Assert.Null(findings.Vitals);
            Assert.Null(findings.Cardiology);
            findings.Dental!.Teeth.Add(new ToothRecord { FdiNumber = 21, Condition = "Çürük" });
            await work.SaveChangesAsync(Ct);
        }

        await using (var work = await _database.UnitOfWork.CreateAsync(Ct))
        {
            var record = await work.ClinicalRecords.GetByIdAsync(id, Ct);
            Assert.Equal([11, 21], record!.ExaminationFindings!.Dental!.Teeth.Select(t => t.FdiNumber));
        }
    }

    [Fact]
    public async Task Database_rejects_overlapping_appointments()
    {
        var (patients, doctors) = await GetPeopleAsync();
        var start = new DateTime(2028, 3, 6, 7, 0, 0, DateTimeKind.Utc);

        Appointment Book(int patient, int doctor, int fromMinute, int toMinute) => new(
            patients[patient].Id, doctors[doctor], start.AddMinutes(fromMinute), start.AddMinutes(toMinute),
            AppointmentType.Consultation);

        await SaveAsync(Book(0, 0, 0, 30));

        // Same doctor, partial overlap.
        await AssertViolationAsync(Book(1, 0, 15, 45), "ex_appointments_doctor_overlap");
        // Same patient with another doctor.
        await AssertViolationAsync(Book(0, 1, 15, 45), "ex_appointments_patient_overlap");
        // Back to back is not an overlap.
        await SaveAsync(Book(1, 0, 30, 60));

        // A cancelled appointment frees its slot.
        var cancelled = Book(2, 0, 120, 150);
        cancelled.Cancel("Test");
        await SaveAsync(cancelled);
        await SaveAsync(Book(3, 0, 120, 150));

        await using var work = await _database.UnitOfWork.CreateAsync(Ct);
        Assert.True(await work.Appointments.HasDoctorOverlapAsync(doctors[0], start, start.AddMinutes(1), null, Ct));
        Assert.False(await work.Appointments.HasDoctorOverlapAsync(
            doctors[0], start.AddMinutes(60), start.AddMinutes(90), null, Ct));
    }

    [Fact]
    public async Task Delete_is_soft_and_frees_partial_unique_indexes()
    {
        Guid patientId;
        Guid allergyId;
        await using (var work = await _database.UnitOfWork.CreateAsync(Ct))
        {
            var patient = NewPatient("200000001");
            allergyId = patient.AddAllergy(AllergenCodes.Latex, "Lateks", AllergySeverity.Mild).Id;
            work.Patients.Add(patient);
            await work.SaveChangesAsync(Ct);
            patientId = patient.Id;
            Assert.StartsWith("H-", patient.ProtocolNumber, StringComparison.Ordinal);
        }

        await using (var work = await _database.UnitOfWork.CreateAsync(Ct))
        {
            var patient = await work.Patients.GetWithMedicalProfileAsync(patientId, Ct);
            work.Repository<PatientAllergy>().Remove(patient!.Allergies.Single());
            await work.SaveChangesAsync(Ct);
        }

        await using (var work = await _database.UnitOfWork.CreateAsync(Ct))
        {
            var patient = await work.Patients.GetWithMedicalProfileAsync(patientId, Ct);
            Assert.Empty(patient!.Allergies);

            patient.AddAllergy(AllergenCodes.Latex, "Lateks", AllergySeverity.Severe);
            await work.SaveChangesAsync(Ct);
        }

        await using var context = await _database.CreateContextAsync(Ct);
        var deleted = await context.PatientAllergies.IgnoreQueryFilters().SingleAsync(a => a.Id == allergyId, Ct);
        Assert.True(deleted.IsDeleted);
        Assert.NotNull(deleted.DeletedAt);
        Assert.NotEqual(default, deleted.CreatedAt);
    }

    [Fact]
    public async Task Deleting_a_parent_with_loaded_children_stays_soft()
    {
        Guid patientId;
        await using (var work = await _database.UnitOfWork.CreateAsync(Ct))
        {
            var patient = NewPatient("200000002");
            patient.AddAllergy(AllergenCodes.Pollen, "Polen", AllergySeverity.Mild);
            work.Patients.Add(patient);
            await work.SaveChangesAsync(Ct);
            patientId = patient.Id;
        }

        await using (var work = await _database.UnitOfWork.CreateAsync(Ct))
        {
            var patient = await work.Patients.GetWithMedicalProfileAsync(patientId, Ct);
            work.Patients.Remove(patient!);
            await work.SaveChangesAsync(Ct);
        }

        await using (var work = await _database.UnitOfWork.CreateAsync(Ct))
        {
            Assert.Null(await work.Patients.GetByIdAsync(patientId, Ct));
        }

        await using var context = await _database.CreateContextAsync(Ct);
        Assert.True(await context.Patients.IgnoreQueryFilters().AnyAsync(p => p.Id == patientId && p.IsDeleted, Ct));
    }

    [Fact]
    public async Task Stale_update_is_rejected()
    {
        var (patients, _) = await GetPeopleAsync();
        var id = patients[^1].Id;

        await using var first = await _database.UnitOfWork.CreateAsync(Ct);
        await using var second = await _database.UnitOfWork.CreateAsync(Ct);
        var firstCopy = await first.Patients.GetByIdAsync(id, Ct);
        var secondCopy = await second.Patients.GetByIdAsync(id, Ct);

        firstCopy!.Phone = "0555 111 11 11";
        await first.SaveChangesAsync(Ct);
        secondCopy!.Phone = "0555 222 22 22";

        var conflict = await Assert.ThrowsAsync<ConcurrencyConflictException>(() => second.SaveChangesAsync(Ct));
        Assert.IsType<DbUpdateConcurrencyException>(conflict.InnerException);
    }

    [Fact]
    public async Task Loaded_aggregates_accept_new_children()
    {
        Guid planId;
        await using (var context = await _database.CreateContextAsync(Ct))
        {
            planId = await context.Treatments.OfType<MultiSessionTherapyPlan>()
                .Where(p => p.Status == TreatmentStatus.Suspended)
                .Select(p => p.Id)
                .FirstAsync(Ct);
        }

        int before;
        await using (var work = await _database.UnitOfWork.CreateAsync(Ct))
        {
            var plan = (MultiSessionTherapyPlan)(await work.ClinicalRecords.GetWithDetailsAsync(planId, Ct))!;
            before = plan.Sessions.Count;
            plan.Resume();
            plan.ScheduleSession(new DateTime(2028, 5, 1, 7, 0, 0, DateTimeKind.Utc), "Egzersiz tedavisi");
            var prescription = plan.IssuePrescription(DateTime.UtcNow);
            var medication = (await work.Repository<Medication>().ListAsync(cancellationToken: Ct))[0];
            prescription.AddItem(medication.Id, "1 tablet", "Günde 1 kez", 3);
            await work.SaveChangesAsync(Ct);
            Assert.StartsWith("R-", prescription.PrescriptionNumber, StringComparison.Ordinal);
        }

        await using (var work = await _database.UnitOfWork.CreateAsync(Ct))
        {
            var plan = (MultiSessionTherapyPlan)(await work.ClinicalRecords.GetWithDetailsAsync(planId, Ct))!;
            Assert.Equal(before + 1, plan.Sessions.Count);
            Assert.Equal(TreatmentStatus.InProgress, plan.Status);
            Assert.Single(Assert.Single(plan.Prescriptions).Items);
        }
    }

    [Theory]
    [InlineData("ışık", "Işık")]
    [InlineData("ibrahim", "Özdemir")]
    [InlineData("ŞİMŞEK", "Şimşek")]
    public async Task Patient_search_handles_turkish_letters(string term, string expectedLastName)
    {
        await using var work = await _database.UnitOfWork.CreateAsync(Ct);

        var found = await work.Patients.SearchAsync(term, 0, 10, Ct);

        Assert.Contains(found, p => p.LastName == expectedLastName);
    }

    private static Patient NewPatient(string nationalIdPrefix) => new()
    {
        FirstName = "Test",
        LastName = "Hasta",
        NationalId = Entities.Common.NationalIdNumber.Complete(nationalIdPrefix),
        BirthDate = new DateOnly(1990, 1, 1),
        Gender = Gender.Female,
    };

    private async Task<(IReadOnlyList<Patient> Patients, IReadOnlyList<Guid> Doctors)> GetPeopleAsync()
    {
        await using var context = await _database.CreateContextAsync(Ct);
        var patients = await context.Patients.AsNoTracking()
            .Where(p => p.LastName != "Hasta")
            .OrderBy(p => p.NationalId)
            .ToListAsync(Ct);
        var doctors = await context.Doctors.OrderBy(d => d.NationalId).Select(d => d.Id).ToListAsync(Ct);
        return (patients, doctors);
    }

    private async Task SaveAsync(Appointment appointment)
    {
        await using var work = await _database.UnitOfWork.CreateAsync(Ct);
        work.Appointments.Add(appointment);
        await work.SaveChangesAsync(Ct);
    }

    private async Task AssertViolationAsync(Appointment appointment, string constraint)
    {
        // The unit of work turns the database error into a message the user can read.
        var exception = await Assert.ThrowsAsync<DomainException>(() => SaveAsync(appointment));
        var update = Assert.IsAssignableFrom<DbUpdateException>(exception.InnerException);
        var postgres = Assert.IsType<PostgresException>(update.InnerException);
        Assert.Equal(PostgresErrorCodes.ExclusionViolation, postgres.SqlState);
        Assert.Equal(constraint, postgres.ConstraintName);
    }
}
