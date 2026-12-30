using Clinora.Business;
using Clinora.Business.Common;
using Clinora.Business.Dtos;
using Clinora.Business.Scheduling;
using Clinora.Business.Security;
using Clinora.Business.Services;
using Clinora.DataAccess.Context;
using Clinora.DataAccess.Seed;
using Clinora.Entities.Common;
using Clinora.Entities.Enums;
using Clinora.Entities.Exceptions;
using Clinora.Entities.Json;
using Clinora.Entities.Medical;
using Clinora.Tests.Persistence;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Clinora.Tests.Business;

/// <summary>Seeded database plus the full business container, without any AI key.</summary>
public sealed class BusinessFixture : IAsyncLifetime
{
    private readonly PostgresFixture _database = new();
    private ServiceProvider? _services;

    /// <summary>Moves a booking to the small hours of today, when no seeded appointment can be in the way.</summary>
    public async Task<DateTime> MoveToTodayAsync(Guid appointmentId, int hour, CancellationToken cancellationToken)
    {
        var start = ClinicTime.ToUtc(ClinicTime.Today(TimeProvider.System), new TimeOnly(hour, 0));
        await using var context = await _database.CreateContextAsync(cancellationToken);
        await context.Database.ExecuteSqlAsync(
            $"UPDATE appointments SET start_at = {start}, end_at = {start.AddMinutes(20)} WHERE id = {appointmentId}",
            cancellationToken);
        return start;
    }

    /// <summary>Moves a therapy session and its booking to the small hours of today.</summary>
    public async Task<DateTime> MoveSessionToTodayAsync(Guid sessionId, int hour, CancellationToken cancellationToken)
    {
        await using var context = await _database.CreateContextAsync(cancellationToken);
        var session = await context.Set<Clinora.Entities.Clinical.TreatmentSession>().AsNoTracking().SingleAsync(s => s.Id == sessionId, cancellationToken);
        var start = await MoveToTodayAsync(session.AppointmentId!.Value, hour, cancellationToken);
        await context.Database.ExecuteSqlAsync(
            $"UPDATE treatment_sessions SET planned_at = {start} WHERE id = {sessionId}", cancellationToken);
        return start;
    }

    public Task<ClinicDbContext> CreateContextAsync(CancellationToken cancellationToken)
        => _database.CreateContextAsync(cancellationToken);

    public T Get<T>()
        where T : notnull
        => _services!.GetRequiredService<T>();

    public async ValueTask InitializeAsync()
    {
        await _database.InitializeAsync();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [$"ConnectionStrings:{DependencyInjection.ConnectionStringName}"] = _database.ConnectionString,
                [DependencyInjection.DemoPasswordKey] = PostgresFixture.DemoPassword,
            })
            .Build();

        _services = new ServiceCollection()
            .AddClinicBusiness(configuration)
            .BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
        await Get<IDatabaseStartup>().InitializeAsync();
    }

    public async ValueTask DisposeAsync()
    {
        if (_services is not null)
        {
            await _services.DisposeAsync();
        }

        await _database.DisposeAsync();
    }
}

public sealed class ServiceTests : IClassFixture<BusinessFixture>
{
    private readonly BusinessFixture _app;

    public ServiceTests(BusinessFixture app) => _app = app;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private Task<UserSession> SignInAsync(string username)
        => _app.Get<IAuthenticationService>().SignInAsync(username, PostgresFixture.DemoPassword, Ct);

    [Fact]
    public async Task New_doctor_and_staff_get_working_logins()
    {
        await SignInAsync(SeedCredentials.AdminUsername);
        var doctors = _app.Get<IDoctorService>();
        var accounts = _app.Get<IUserAccountService>();
        var authentication = _app.Get<IAuthenticationService>();
        var department = (await _app.Get<IDepartmentService>().ListAsync(Ct)).Single(d => d.Code == "DAH");

        var doctorId = await doctors.SaveAsync(
            new DoctorEditModel
            {
                FirstName = "Işıl",
                LastName = "Irmak",
                NationalId = NationalIdNumber.Complete("300000010"),
                BirthDate = new DateOnly(1988, 1, 1),
                DepartmentId = department.Id,
                DiplomaNumber = "DPL-HESAP",
            }, Ct);
        var owner = new AccountOwner(doctorId, null);
        Assert.Null(await accounts.GetAsync(owner, Ct));

        var model = new AccountEditModel { DoctorId = doctorId, Username = " DR.IRMAK ", Password = "kisa", Role = UserRole.Doctor };
        await Assert.ThrowsAsync<ValidationException>(() => accounts.SaveAsync(model, Ct));
        model.Password = string.Empty;
        await Assert.ThrowsAsync<ValidationException>(() => accounts.SaveAsync(model, Ct));
        model.Password = "Deneme123";
        model.Role = UserRole.Admin;
        await Assert.ThrowsAsync<ValidationException>(() => accounts.SaveAsync(model, Ct));
        model.Role = UserRole.Doctor;
        await accounts.SaveAsync(model, Ct);
        Assert.Equal("dr.irmak", (await accounts.GetAsync(owner, Ct))!.Username);
        Assert.True((await doctors.ListAsync(Ct)).Single(d => d.Id == doctorId).HasAccount);

        // A taken username is refused.
        await Assert.ThrowsAsync<DomainException>(() => accounts.SaveAsync(
            new AccountEditModel { DoctorId = doctorId, Username = SeedCredentials.AdminUsername, Password = "Deneme123", Role = UserRole.Doctor }, Ct));

        var session = await authentication.SignInAsync("DR.IRMAK", "Deneme123", Ct);
        Assert.Equal(doctorId, session.DoctorId);
        await Assert.ThrowsAsync<AccessDeniedException>(() => accounts.SaveAsync(model, Ct));

        // Password reset replaces the old password; revoking closes the account.
        await SignInAsync(SeedCredentials.AdminUsername);
        model.Password = "Yenisi456";
        await accounts.SaveAsync(model, Ct);
        await Assert.ThrowsAsync<DomainException>(() => authentication.SignInAsync("dr.irmak", "Deneme123", Ct));
        await authentication.SignInAsync("dr.irmak", "Yenisi456", Ct);

        // An empty password keeps the old one, so a username can change alone.
        await SignInAsync(SeedCredentials.AdminUsername);
        model.Username = "dr.isil";
        model.Password = string.Empty;
        await accounts.SaveAsync(model, Ct);
        await authentication.SignInAsync("dr.isil", "Yenisi456", Ct);
        await SignInAsync(SeedCredentials.AdminUsername);
        model.Username = "dr.irmak";
        await accounts.SaveAsync(model, Ct);

        var admin = await SignInAsync(SeedCredentials.AdminUsername);
        await Assert.ThrowsAsync<DomainException>(() => accounts.RevokeAsync(new AccountOwner(null, admin.StaffId), Ct));
        await accounts.RevokeAsync(owner, Ct);
        await Assert.ThrowsAsync<DomainException>(() => authentication.SignInAsync("dr.irmak", "Yenisi456", Ct));
    }

    /// <summary>A weekday far enough ahead to be free of seeded appointments.</summary>
    private static DateTime Slot(int weekOffset, int hour)
    {
        var date = ClinicTime.Today(TimeProvider.System).AddDays(70 + (7 * weekOffset));
        while (date.DayOfWeek != DayOfWeek.Tuesday)
        {
            date = date.AddDays(1);
        }

        return ClinicTime.ToUtc(date, new TimeOnly(hour, 0));
    }

    private async Task<Guid> PatientIdAsync(string name)
        => (await _app.Get<IPatientService>().SearchAsync(name, cancellationToken: Ct))[0].Id;

    private async Task<Guid> MedicationIdAsync(string tradeName)
        => (await _app.Get<IMedicationService>().ListAsync(Ct)).Single(m => m.TradeName == tradeName).Id;

    [Fact]
    public async Task Sign_in_is_case_insensitive_and_locks_after_failures()
    {
        var authentication = _app.Get<IAuthenticationService>();
        var session = await SignInAsync("  ADMIN ");
        Assert.Equal(UserRole.Admin, session.Role);

        for (var i = 0; i < 5; i++)
        {
            await Assert.ThrowsAsync<DomainException>(() => authentication.SignInAsync("kabul2", "yanlış", Ct));
        }

        var locked = await Assert.ThrowsAsync<DomainException>(() => SignInAsync("kabul2"));
        Assert.Contains("hatalı deneme", locked.Message, StringComparison.Ordinal);
        await Assert.ThrowsAsync<DomainException>(() => authentication.SignInAsync("yok", "x", Ct));
        authentication.SignOut();
        await Assert.ThrowsAsync<AccessDeniedException>(
            () => _app.Get<IPatientService>().SearchAsync(null, cancellationToken: Ct));
    }

    [Fact]
    public async Task Reception_sees_no_clinical_data()
    {
        await SignInAsync(SeedCredentials.ReceptionUsername);

        await Assert.ThrowsAsync<AccessDeniedException>(
            () => _app.Get<ITreatmentService>().ListAsync(cancellationToken: Ct));
        var history = await _app.Get<IPatientService>().GetHistoryAsync(await PatientIdAsync("Yıldız"), Ct);
        Assert.Empty(history.Treatments);
        await Assert.ThrowsAsync<AccessDeniedException>(
            () => _app.Get<IDepartmentService>().SaveAsync(new DepartmentEditModel { Code = "X", Name = "Y" }, Ct));
    }

    [Fact]
    public async Task Consultation_runs_from_appointment_to_acknowledged_prescription()
    {
        var doctor = await SignInAsync(SeedCredentials.InternalMedicineUsername);
        var appointments = _app.Get<IAppointmentService>();
        var treatments = _app.Get<ITreatmentService>();
        var prescriptions = _app.Get<IPrescriptionService>();
        var start = Slot(0, 10);

        var model = new AppointmentEditModel
        {
            PatientId = await PatientIdAsync("Ayşe Yılmaz"),
            DoctorId = doctor.DoctorId!.Value,
            StartAt = start,
            EndAt = start.AddMinutes(20),
        };
        // The front desk books the first visit; the doctor takes over from there.
        await SignInAsync(SeedCredentials.ReceptionUsername);
        var appointmentId = await appointments.SaveAsync(model, Ct);

        var conflicts = await appointments.CheckAsync(model, Ct);
        Assert.Contains(conflicts, c => c.Kind == ConflictKind.DoctorBusy);
        await Assert.ThrowsAsync<DomainException>(() => appointments.SaveAsync(model, Ct));
        var slots = await appointments.FindFreeSlotsAsync(
            doctor.DoctorId.Value, DateOnly.FromDateTime(ClinicTime.ToLocal(start)), Ct);
        Assert.DoesNotContain(slots, s => s.StartAt == start);
        await SignInAsync(SeedCredentials.InternalMedicineUsername);

        // Opening the record marks the arrival, which is refused before the day of the appointment.
        var early = await Assert.ThrowsAsync<DomainException>(() => treatments.OpenConsultationAsync(appointmentId, Ct));
        Assert.Contains("İleri tarihli", early.Message);
        await _app.MoveToTodayAsync(appointmentId, 1, Ct);
        var id = await treatments.OpenConsultationAsync(appointmentId, Ct);
        Assert.Equal(id, await treatments.OpenConsultationAsync(appointmentId, Ct));
        await Assert.ThrowsAsync<DomainException>(() => treatments.CompleteAsync(id, Ct));

        var detail = await treatments.GetAsync(id, Ct);
        await treatments.SaveClinicalDataAsync(
            new ClinicalDataModel
            {
                TreatmentId = id,
                DiagnosisCode = "J02.9",
                DiagnosisName = "Akut farenjit",
                Findings = new ExaminationFindings { Specialty = ExaminationSpecialty.General },
                Version = detail.Version,
            }, Ct);
        await Assert.ThrowsAsync<ConcurrencyConflictException>(() => treatments.SaveClinicalDataAsync(
            new ClinicalDataModel { TreatmentId = id, Version = detail.Version }, Ct));

        var amoxicillin = await MedicationIdAsync("Amoksisilin 500 mg");
        var risk = await prescriptions.CheckAsync(id, [amoxicillin], Ct);
        Assert.Equal(RiskSeverity.Critical, risk.OverallSeverity);

        var request = new PrescriptionRequest
        {
            TreatmentId = id,
            Items = [new PrescriptionItemModel { MedicationId = amoxicillin, Dose = "1", Frequency = "2x1" }],
        };
        var refused = await Assert.ThrowsAsync<RiskAcknowledgementRequiredException>(
            () => prescriptions.IssueAsync(request, Ct));
        Assert.Equal(RiskSeverity.Critical, refused.Assessment!.OverallSeverity);

        request.RiskAcknowledgementReason = "Test: alerji testi negatif.";
        await prescriptions.IssueAsync(request, Ct);

        // The running prescription now counts as current medication.
        var second = await prescriptions.CheckAsync(id, [amoxicillin], Ct);
        Assert.Contains(second.Findings, f => f.Category == RiskCategory.Duplicate);

        // Asking the copilot about the drug just prescribed must not call it a duplicate of itself.
        var review = await _app.Get<IAIAnalysisService>().AssessRiskAsync(id, [amoxicillin], [], Ct);
        Assert.DoesNotContain(review.Result.Findings, f => f.Category == RiskCategory.Duplicate);
        Assert.Equal(RiskSeverity.Critical, review.Result.OverallSeverity);

        await treatments.CompleteAsync(id, Ct);
        var completed = await treatments.GetAsync(id, Ct);
        Assert.Equal(TreatmentStatus.Completed, completed.Status);
        Assert.Single(completed.Prescriptions);
        var history = await _app.Get<IPatientService>().GetHistoryAsync(model.PatientId, Ct);
        Assert.Equal(AppointmentStatus.Completed, history.Appointments.Single(a => a.Id == appointmentId).Status);

        // Another doctor may read but not change it.
        await SignInAsync(SeedCredentials.CardiologyUsername);
        await treatments.GetAsync(id, Ct);
        await Assert.ThrowsAsync<AccessDeniedException>(() => prescriptions.IssueAsync(request, Ct));

        // The report picker marks each doctor's own patients, and only the record owner may approve.
        var reports = _app.Get<IAiReportService>();
        var locked = (await reports.ListAsync(model.PatientId, Ct)).First(r => r is { ReviewedAt: null, CanReview: false });

        await SignInAsync(SeedCredentials.InternalMedicineUsername);
        var option = (await reports.ListPatientsAsync(Ct)).Single(p => p.Id == model.PatientId);
        Assert.True(option.IsMine);
        Assert.True(option.ReportCount > 0);
        Assert.True(option.UnreviewedCount > 0);
        Assert.Equal(RiskSeverity.Critical, option.HighestSeverity);
        Assert.True((await reports.ListAsync(model.PatientId, Ct)).Single(r => r.Id == locked.Id).CanReview);
        var waiting = await reports.GetPendingAsync(Ct);
        Assert.True(waiting.HighRiskCount > 0);
        await reports.MarkReviewedAsync(locked.Id, Ct);
        Assert.Equal(waiting.Count - 1, (await reports.GetPendingAsync(Ct)).Count);
        Assert.False((await reports.ListAsync(model.PatientId, Ct)).Single(r => r.Id == locked.Id).CanReview);

        await SignInAsync(SeedCredentials.AdminUsername);
        await Assert.ThrowsAsync<AccessDeniedException>(() => reports.ListPatientsAsync(Ct));
    }

    [Fact]
    public async Task Users_may_change_only_their_own_contact_details()
    {
        var doctorSession = await SignInAsync(SeedCredentials.CardiologyUsername);
        var settings = _app.Get<IAccountSettingsService>();

        var profile = await settings.GetProfileAsync(Ct);
        Assert.True(profile.HasPerson);
        Assert.Equal(SeedCredentials.CardiologyUsername, profile.Username);
        Assert.Equal(UserRole.Doctor, profile.Role);
        Assert.NotEmpty(profile.Position);
        Assert.Contains("Dr.", profile.FullName);

        await Assert.ThrowsAsync<DomainException>(
            () => settings.SaveContactAsync(new ContactModel { Phone = "abc" }, Ct));
        await Assert.ThrowsAsync<DomainException>(
            () => settings.SaveContactAsync(new ContactModel { Email = "yanlis" }, Ct));

        await settings.SaveContactAsync(new ContactModel { Phone = " 0555 111 22 33 ", Email = "dr@ornek.test" }, Ct);
        var saved = await settings.GetProfileAsync(Ct);
        Assert.Equal("0555 111 22 33", saved.Phone);
        Assert.Equal("dr@ornek.test", saved.Email);

        // The change is on the signed-in doctor's own record, visible to the administrator.
        await SignInAsync(SeedCredentials.AdminUsername);
        var listed = (await _app.Get<IDoctorService>().ListAsync(Ct)).Single(d => d.Id == doctorSession.DoctorId);
        Assert.Equal("0555 111 22 33", listed.Phone);

        // Clearing a field is allowed.
        await SignInAsync(SeedCredentials.CardiologyUsername);
        await settings.SaveContactAsync(new ContactModel(), Ct);
        Assert.Null((await settings.GetProfileAsync(Ct)).Phone);
    }

    [Fact]
    public async Task Therapy_plan_with_offline_ai_keeps_the_calendar_consistent()

    {
        await SignInAsync(SeedCredentials.PhysiotherapyUsername);
        var treatments = _app.Get<ITreatmentService>();
        var ai = _app.Get<IAIAnalysisService>();
        var patientId = await PatientIdAsync("Ali Çelik");
        Assert.Equal(AiProviderKind.Offline, ai.PreferredProvider);

        var planId = await treatments.CreateTherapyPlanAsync(
            new TherapyPlanModel { PatientId = patientId, PlannedSessionCount = 3, TherapyGoal = "Ağrı kontrolü" }, Ct);
        await treatments.StartAsync(planId, Ct);

        // Opening a record shows a preview without creating a report; a requested summary replaces it.
        var history = _app.Get<IAiReportService>();
        var before = (await history.ListAsync(patientId, Ct)).Count;
        var preview = await ai.PreviewPatientAsync(planId, Ct);
        Assert.Null(preview.CreatedAt);
        Assert.NotEmpty(preview.Summary.Overview);
        Assert.Equal(before, (await history.ListAsync(patientId, Ct)).Count);
        await ai.SummarizePatientAsync(planId, Ct);
        Assert.NotNull((await ai.PreviewPatientAsync(planId, Ct)).CreatedAt);

        var session = new SessionScheduleModel
        {
            TreatmentId = planId,
            StartAt = Slot(1, 11),
            ProcedureName = "Egzersiz tedavisi",
        };
        var firstSession = await treatments.ScheduleSessionAsync(session, Ct);
        var firstAppointment = (await _app.Get<IAppointmentService>()
            .GetCalendarAsync(session.StartAt, session.StartAt.AddMinutes(1), cancellationToken: Ct))
            .Single(a => a.PatientId == patientId);
        // Cancelling the session appointment from the calendar releases the session and its quota.
        await _app.Get<IAppointmentService>().CancelAsync(firstAppointment.Id, "Hasta gelemeyecek", Ct);
        Assert.Empty((await treatments.GetAsync(planId, Ct)).Sessions);
        firstSession = await treatments.ScheduleSessionAsync(session, Ct);

        // On a busy hour the danger is named, not the calendar.
        session.ProcedureName = "TENS uygulaması";
        var danger = await Assert.ThrowsAsync<DomainException>(() => treatments.ScheduleSessionAsync(session, Ct));
        Assert.Contains("uygulanamaz", danger.Message, StringComparison.Ordinal);
        session.ProcedureName = "Egzersiz tedavisi";

        await treatments.SuspendAsync(planId, "Seyahat", Ct);
        Assert.Empty((await treatments.GetAsync(planId, Ct)).Sessions);
        await treatments.ResumeAsync(planId, Ct);

        // The released slot can be booked again.
        var again = await treatments.ScheduleSessionAsync(session, Ct);
        Assert.NotEqual(firstSession, again);
        var early = await Assert.ThrowsAsync<DomainException>(() => treatments.CompleteSessionAsync(planId, again, 4, "İyi", Ct));
        Assert.Contains("İleri tarihli", early.Message, StringComparison.Ordinal);
        await _app.MoveSessionToTodayAsync(again, 1, Ct);
        await treatments.CompleteSessionAsync(planId, again, 4, "İyi", Ct);
        Assert.Equal(33, (await treatments.GetAsync(planId, Ct)).Progress);

        var risk = await ai.AssessRiskAsync(planId, [], ["TENS uygulaması"], Ct);
        Assert.True(risk.IsOfflineFallback);
        Assert.Equal(RiskSeverity.Critical, risk.Result.OverallSeverity);

        var combined = await ai.AnalyzeAsync(
            planId, "Ali Çelik bel ağrısı tarifliyor.", [await MedicationIdAsync("İbuprofen 400 mg")], [], Ct);
        Assert.Equal("Bel ağrısı", combined.StructuredChiefComplaint);
        Assert.Equal("Offline Demo Motoru", combined.ProviderUsed);
        Assert.NotEmpty(combined.PatientCareInstructions);

        var reports = _app.Get<IAiReportService>();
        await reports.MarkReviewedAsync(risk.ReportId!.Value, Ct);
        var stored = await reports.ListAsync(patientId, Ct);
        Assert.NotNull(stored.Single(r => r.Id == risk.ReportId).ReviewedAt);
        Assert.Contains("API anahtarı", stored.Single(r => r.Id == risk.ReportId).FallbackTrail, StringComparison.Ordinal);

        // The number of sessions can grow or shrink, but not below what is already done or booked.
        await Assert.ThrowsAsync<DomainException>(() => treatments.ChangeSessionCountAsync(planId, 0, Ct));
        await treatments.ChangeSessionCountAsync(planId, 2, Ct);
        Assert.Equal(50, (await treatments.GetAsync(planId, Ct)).Progress);

        var third = await treatments.ScheduleSessionAsync(
            new SessionScheduleModel { TreatmentId = planId, StartAt = Slot(2, 11), ProcedureName = "Manuel terapi" }, Ct);
        await Assert.ThrowsAsync<DomainException>(() => treatments.ChangeSessionCountAsync(planId, 1, Ct));
        await treatments.CancelAsync(planId, "Hasta isteği", Ct);
        var cancelled = await treatments.GetAsync(planId, Ct);
        Assert.Equal(TreatmentStatus.Cancelled, cancelled.Status);
        Assert.Equal(SessionStatus.Cancelled, cancelled.Sessions.Single(s => s.Id == third).Status);
    }

    [Fact]
    public async Task Patient_profile_is_synchronised_and_history_protects_against_deletion()
    {
        await SignInAsync(SeedCredentials.ReceptionUsername);
        var patients = _app.Get<IPatientService>();

        var model = new PatientEditModel
        {
            FirstName = "Deneme",
            LastName = "Kişi",
            NationalId = NationalIdNumber.Complete("300000001"),
            BirthDate = new DateOnly(1970, 5, 5),
        };
        var id = await patients.SaveAsync(model, Ct);
        await Assert.ThrowsAsync<ValidationException>(() => patients.SaveAsync(new PatientEditModel(), Ct));
        await Assert.ThrowsAsync<DomainException>(() => patients.SaveAsync(model, Ct));

        // A doctor neither registers nor removes patients, but keeps the medical part of the card.
        await SignInAsync(SeedCredentials.InternalMedicineUsername);
        await Assert.ThrowsAsync<AccessDeniedException>(() => patients.SaveAsync(model, Ct));
        await Assert.ThrowsAsync<AccessDeniedException>(() => patients.DeleteAsync(id, Ct));
        var card = await patients.GetAsync(id, Ct);
        card.Allergies.Add(new AllergyModel { AllergenCode = AllergenCodes.Latex, AllergenName = "Lateks" });
        await patients.SaveAsync(card, Ct);

        var edit = await patients.GetAsync(id, Ct);
        Assert.Single(edit.Allergies);
        edit.Allergies.Clear();
        edit.Medications.Add(new CurrentMedicationModel { FreeTextName = "Varfarin 5mg (dış merkez)" });
        edit.ChronicConditions.Add(new ChronicConditionModel { Icd10Code = "I48", Name = "Atriyal fibrilasyon" });
        await patients.SaveAsync(edit, Ct);

        var reloaded = await patients.GetAsync(id, Ct);
        Assert.Empty(reloaded.Allergies);
        Assert.Single(reloaded.Medications);
        Assert.Single(reloaded.ChronicConditions);

        await SignInAsync(SeedCredentials.ReceptionUsername);
        await patients.DeleteAsync(id, Ct);
        await Assert.ThrowsAsync<EntityNotFoundException>(() => patients.GetAsync(id, Ct));

        var seeded = await PatientIdAsync("Fatma Demir");
        await Assert.ThrowsAsync<DomainException>(() => patients.DeleteAsync(seeded, Ct));
    }

    [Fact]
    public async Task Organization_rules_are_enforced()
    {
        await SignInAsync(SeedCredentials.AdminUsername);
        var departments = _app.Get<IDepartmentService>();
        var doctors = _app.Get<IDoctorService>();

        var internalMedicine = (await departments.ListAsync(Ct)).Single(d => d.Code == "DAH");
        await Assert.ThrowsAsync<DomainException>(() => departments.DeleteAsync(internalMedicine.Id, Ct));

        var doctorId = await doctors.SaveAsync(
            new DoctorEditModel
            {
                FirstName = "Yeni",
                LastName = "Hekim",
                NationalId = NationalIdNumber.Complete("300000002"),
                BirthDate = new DateOnly(1990, 1, 1),
                DepartmentId = internalMedicine.Id,
                DiplomaNumber = "DPL-TEST",
                WorkingHours = [new WorkingHourModel { DayOfWeek = DayOfWeek.Monday, StartTime = new(9, 0), EndTime = new(12, 0) }],
            }, Ct);

        var edit = await doctors.GetAsync(doctorId, Ct);
        edit.WorkingHours[0].EndTime = new TimeOnly(13, 0);
        edit.WorkingHours.Add(new WorkingHourModel { DayOfWeek = DayOfWeek.Friday, StartTime = new(9, 0), EndTime = new(12, 0) });
        await doctors.SaveAsync(edit, Ct);
        Assert.Equal(2, (await doctors.GetAsync(doctorId, Ct)).WorkingHours.Count);

        await doctors.DeleteAsync(doctorId, Ct);
        Assert.DoesNotContain(await doctors.ListAsync(Ct), d => d.Id == doctorId);
    }

    [Fact]
    public async Task Patient_search_ignores_turkish_letters()
    {
        await SignInAsync(SeedCredentials.AdminUsername);
        var patients = _app.Get<IPatientService>();

        Assert.Contains(await patients.SearchAsync("ayse yilmaz", cancellationToken: Ct), p => p.FullName == "Ayşe Yılmaz");
        Assert.Contains(await patients.SearchAsync("AYŞE", cancellationToken: Ct), p => p.FullName == "Ayşe Yılmaz");
        Assert.Contains(await patients.SearchAsync("celik", cancellationToken: Ct), p => p.FullName == "Ali Çelik");
    }

    [Fact]
    public async Task Reception_edits_do_not_touch_the_medical_profile()

    {
        await SignInAsync(SeedCredentials.ReceptionUsername);
        var patients = _app.Get<IPatientService>();
        var id = await PatientIdAsync("Mehmet Kaya");

        var model = await patients.GetAsync(id, Ct);
        Assert.Empty(model.ChronicConditions);
        Assert.Empty(model.Medications);
        model.Phone = "0555 123 45 67";
        await patients.SaveAsync(model, Ct);

        await SignInAsync(SeedCredentials.InternalMedicineUsername);
        var reloaded = await patients.GetAsync(id, Ct);
        Assert.Equal("0555 123 45 67", reloaded.Phone);
        Assert.Single(reloaded.ChronicConditions);
        Assert.Equal(2, reloaded.Medications.Count);
    }

    [Fact]
    public async Task Saving_a_patient_unchanged_keeps_catalogue_medications()
    {
        await SignInAsync(SeedCredentials.InternalMedicineUsername);
        var patients = _app.Get<IPatientService>();
        var id = await PatientIdAsync("Fatma Demir");

        var model = await patients.GetAsync(id, Ct);
        var before = model.Medications.Select(m => m.MedicationId).Order().ToList();
        Assert.All(before, medicationId => Assert.NotNull(medicationId));
        await patients.SaveAsync(model, Ct);

        var after = await patients.GetAsync(id, Ct);
        Assert.Equal(before, after.Medications.Select(m => m.MedicationId).Order());

        // Switching between catalogue and free text works in both directions.
        var other = await MedicationIdAsync("Metformin 1000 mg");
        after.Medications[0].MedicationId = other;
        after.Medications[1].MedicationId = null;
        after.Medications[1].FreeTextName = "Dış merkez ilacı";
        await patients.SaveAsync(after, Ct);

        var changed = await patients.GetAsync(id, Ct);
        Assert.Contains(changed.Medications, m => m.MedicationId == other);
        Assert.Contains(changed.Medications, m => m.MedicationId == null && m.FreeTextName == "Dış merkez ilacı");
    }

    [Fact]
    public async Task Calendar_actions_move_sessions_and_protect_open_consultations()
    {
        var doctor = await SignInAsync(SeedCredentials.PhysiotherapyUsername);
        var appointments = _app.Get<IAppointmentService>();
        var treatments = _app.Get<ITreatmentService>();
        var patientId = await PatientIdAsync("Zeynep Şahin");
        var start = Slot(3, 9);

        var planId = await treatments.CreateTherapyPlanAsync(
            new TherapyPlanModel { PatientId = patientId, PlannedSessionCount = 2, TherapyGoal = "Mobilite" }, Ct);
        await treatments.StartAsync(planId, Ct);
        var sessionId = await treatments.ScheduleSessionAsync(
            new SessionScheduleModel { TreatmentId = planId, StartAt = start, ProcedureName = "Egzersiz" }, Ct);

        async Task<AppointmentDto> AtAsync(DateTime instant)
            => (await appointments.GetCalendarAsync(instant, instant.AddMinutes(1), [doctor.DoctorId!.Value], Ct)).Single();

        await appointments.ConfirmAsync((await AtAsync(start)).Id, Ct);
        var booked = await AtAsync(start);
        var later = start.AddHours(1);
        await appointments.SaveAsync(
            new AppointmentEditModel
            {
                Id = booked.Id,
                PatientId = booked.PatientId,
                DoctorId = booked.DoctorId,
                StartAt = later,
                EndAt = later.AddMinutes(45),
                Type = booked.Type,
                Version = booked.Version,
            }, Ct);
        Assert.Equal(later, (await treatments.GetAsync(planId, Ct)).Sessions.Single().PlannedAt);

        await Assert.ThrowsAsync<DomainException>(() => treatments.MarkSessionMissedAsync(planId, sessionId, Ct));
        later = await _app.MoveSessionToTodayAsync(sessionId, 0, Ct);
        await treatments.MarkSessionMissedAsync(planId, sessionId, Ct);
        Assert.Equal(AppointmentStatus.NoShow, (await AtAsync(later)).Status);

        var visit = Slot(3, 14);
        var visitId = await appointments.SaveAsync(
            new AppointmentEditModel
            {
                PatientId = patientId,
                DoctorId = doctor.DoctorId!.Value,
                StartAt = visit,
                EndAt = visit.AddMinutes(45),
            }, Ct);
        visit = await _app.MoveToTodayAsync(visitId, 2, Ct);
        var consultationId = await treatments.OpenConsultationAsync(visitId, Ct);
        await Assert.ThrowsAsync<DomainException>(() => appointments.CancelAsync(visitId, "x", Ct));
        await treatments.CancelAsync(consultationId, "Yanlış kayıt", Ct);

        // Cancelling the consultation also ends the visit, so the patient is no longer shown as inside.
        var ended = (await appointments.GetCalendarAsync(visit, visit.AddMinutes(1), [doctor.DoctorId!.Value], Ct))
            .Single(a => a.Id == visitId);
        Assert.Equal(AppointmentStatus.Cancelled, ended.Status);

        var listed = await treatments.ListAsync(TreatmentStatus.InProgress, Ct);
        Assert.Contains(listed, t => t.Id == planId);
        Assert.All(listed, t => Assert.Equal(TreatmentStatus.InProgress, t.Status));
    }

    [Fact]
    public async Task Staff_records_are_managed_and_a_doctor_with_history_stays()
    {
        await SignInAsync(SeedCredentials.AdminUsername);
        var staff = _app.Get<IStaffService>();

        var id = await staff.SaveAsync(
            new StaffEditModel
            {
                FirstName = "Yeni",
                LastName = "Personel",
                NationalId = NationalIdNumber.Complete("300000003"),
                BirthDate = new DateOnly(1995, 1, 1),
                HireDate = new DateOnly(2025, 1, 1),
                Position = StaffPosition.Technician,
            }, Ct);
        var model = await staff.GetAsync(id, Ct);
        model.Position = StaffPosition.Nurse;
        await staff.SaveAsync(model, Ct);
        Assert.Equal("Hemşire", (await staff.ListAsync(Ct)).Single(s => s.Id == id).RoleTitle);
        await staff.DeleteAsync(id, Ct);

        var doctors = _app.Get<IDoctorService>();
        var withHistory = (await doctors.ListAsync(Ct)).Single(d => d.FullName == "Nilay Eren");
        await Assert.ThrowsAsync<DomainException>(() => doctors.DeleteAsync(withHistory.Id, Ct));
        await doctors.RevokeAccountAsync(withHistory.Id, Ct);
        Assert.False((await doctors.ListAsync(Ct)).Single(d => d.Id == withHistory.Id).HasAccount);
    }
}
