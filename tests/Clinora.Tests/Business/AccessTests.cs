using Clinora.Business.Common;
using Clinora.Business.Dtos;
using Clinora.Business.Scheduling;
using Clinora.Business.Security;
using Clinora.Business.Services;
using Clinora.DataAccess.Seed;
using Clinora.Entities.Common;
using Clinora.Entities.Enums;
using Clinora.Entities.Exceptions;
using Clinora.Entities.People;
using Clinora.Entities.Security;
using Clinora.Tests.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Clinora.Tests.Business;

/// <summary>Who may do what, and what the activity log keeps about it.</summary>
public sealed class AccessTests : IClassFixture<BusinessFixture>
{
    private readonly BusinessFixture _app;

    public AccessTests(BusinessFixture app) => _app = app;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private Task<UserSession> SignInAsync(string username)
        => _app.Get<IAuthenticationService>().SignInAsync(username, PostgresFixture.DemoPassword, Ct);

    /// <summary>The complete matrix: a new permission or a changed role has to be decided here too.</summary>
    [Theory]
    [InlineData(Permission.ManageOrganization, true, false, false)]
    [InlineData(Permission.ViewPatients, true, true, true)]
    [InlineData(Permission.EditPatients, true, true, true)]
    [InlineData(Permission.RegisterPatients, true, false, true)]
    [InlineData(Permission.ViewAppointments, true, true, true)]
    [InlineData(Permission.ManageAppointments, true, false, true)]
    [InlineData(Permission.ViewClinical, false, true, false)]
    [InlineData(Permission.EditClinical, false, true, false)]
    [InlineData(Permission.UseAi, false, true, false)]
    [InlineData(Permission.ViewAiReports, false, true, false)]
    [InlineData(Permission.ViewDashboard, true, true, false)]
    [InlineData(Permission.ManageOwnAccount, true, true, true)]
    [InlineData(Permission.ViewAuditLog, true, false, false)]
    public void Every_role_has_exactly_its_permissions(Permission permission, bool admin, bool doctor, bool receptionist)
    {
        var context = new UserSessionContext();
        Assert.False(context.Has(permission));
        foreach (var (role, expected) in new[]
                 {
                     (UserRole.Admin, admin), (UserRole.Doctor, doctor), (UserRole.Receptionist, receptionist),
                 })
        {
            context.SignIn(new UserSession(Guid.NewGuid(), "x", "x", role, null, null));
            Assert.Equal(expected, context.Has(permission));
        }
    }

    [Fact]
    public void The_matrix_covers_every_permission()
    {
        var covered = typeof(AccessTests).GetMethod(nameof(Every_role_has_exactly_its_permissions))!
            .GetCustomAttributes(typeof(InlineDataAttribute), false).Length;
        Assert.Equal(Enum.GetValues<Permission>().Length, covered);
    }

    [Theory]
    [InlineData(SeedCredentials.AdminUsername)]
    [InlineData(SeedCredentials.ReceptionUsername)]
    public async Task Medical_records_are_closed_to_everyone_but_doctors(string username)
    {
        await SignInAsync(username);
        var patient = (await _app.Get<IPatientService>().SearchAsync("Ayşe Yılmaz", cancellationToken: Ct))[0].Id;
        var treatments = _app.Get<ITreatmentService>();
        var reports = _app.Get<IAiReportService>();

        await Assert.ThrowsAsync<AccessDeniedException>(() => treatments.ListAsync(cancellationToken: Ct));
        await Assert.ThrowsAsync<AccessDeniedException>(() => treatments.GetAsync(Guid.NewGuid(), Ct));
        await Assert.ThrowsAsync<AccessDeniedException>(() => reports.ListPatientsAsync(Ct));
        await Assert.ThrowsAsync<AccessDeniedException>(() => reports.ListAsync(patient, Ct));
        Assert.Empty((await _app.Get<IPatientService>().GetAsync(patient, Ct)).Allergies);
    }

    [Fact]
    public async Task Saving_without_clinical_permission_keeps_the_medical_profile()
    {
        var patients = _app.Get<IPatientService>();
        await SignInAsync(SeedCredentials.AdminUsername);
        var id = (await patients.SearchAsync("Ayşe Yılmaz", cancellationToken: Ct))[0].Id;
        var model = await patients.GetAsync(id, Ct);
        model.Address = "Yeni adres";
        await patients.SaveAsync(model, Ct);

        await SignInAsync(SeedCredentials.InternalMedicineUsername);
        var reloaded = await patients.GetAsync(id, Ct);
        Assert.Equal("Yeni adres", reloaded.Address);
        Assert.Contains(reloaded.Allergies, a => a.AllergenName == "Penisilin");
    }

    [Fact]
    public async Task The_log_tells_who_changed_which_field_but_not_the_value()
    {
        var patients = _app.Get<IPatientService>();
        var doctor = await SignInAsync(SeedCredentials.InternalMedicineUsername);
        var id = (await patients.SearchAsync("Mehmet Kaya", cancellationToken: Ct))[0].Id;
        var model = await patients.GetAsync(id, Ct);
        await patients.GetAsync(id, Ct);
        model.Address = "Gizli Sokak 7";
        await patients.SaveAsync(model, Ct);
        var other = (await patients.SearchAsync("Zeynep", cancellationToken: Ct))[0].Id;
        await patients.GetHistoryAsync(other, Ct);

        var today = ClinicTime.Today(TimeProvider.System);
        await Assert.ThrowsAsync<AccessDeniedException>(() => _app.Get<IAuditService>().ListAsync(today, today, Ct));

        await SignInAsync(SeedCredentials.AdminUsername);
        var all = await _app.Get<IAuditService>().ListAsync(today, today, Ct);
        Assert.Contains(all, l => l.SubjectId == other && l.UserName == doctor.DisplayName && l.Action == AuditAction.Viewed);
        var lines = all.Where(l => l.SubjectId == id && l.UserName == doctor.DisplayName).ToList();
        // Two looks within a few minutes are one visit.
        Assert.Single(lines, l => l.Action == AuditAction.Viewed);
        var change = Assert.Single(lines, l => l.Action == AuditAction.Updated && l.Subject == nameof(Patient));
        Assert.Contains(nameof(Patient.Address), change.Detail);
        Assert.DoesNotContain("Gizli", change.Detail);
        Assert.StartsWith("Mehmet Kaya", change.SubjectName);
    }

    [Fact]
    public async Task A_stranger_learns_nothing_from_the_sign_in_answers()
    {
        var authentication = _app.Get<IAuthenticationService>();
        async Task<string> RefusedAsync(string username, string password)
            => (await Assert.ThrowsAsync<DomainException>(() => authentication.SignInAsync(username, password, Ct))).Message;

        var unknown = await RefusedAsync("boyle.biri.yok", "Yanlis-1234");
        for (var attempt = 0; attempt < UserAccount.MaxFailedLogins; attempt++)
        {
            Assert.Equal(unknown, await RefusedAsync(SeedCredentials.PhysiotherapyUsername, "Yanlis-1234"));
        }

        // Locked now: even the right password gets the same answer.
        Assert.Equal(unknown, await RefusedAsync(SeedCredentials.PhysiotherapyUsername, PostgresFixture.DemoPassword));

        await using var context = await _app.CreateContextAsync(Ct);
        var failures = await context.AuditEntries.Where(a => a.Action == AuditAction.SignInFailed).ToListAsync(Ct);
        Assert.True(failures.Count >= UserAccount.MaxFailedLogins + 2);
        Assert.DoesNotContain(failures, f => f.Detail!.Contains("boyle", StringComparison.Ordinal));
    }

    private async Task<TimeSlot> FreeSlotAsync(Guid doctorId, int daysAhead)
    {
        var date = ClinicTime.Today(TimeProvider.System).AddDays(daysAhead);
        for (; ; date = date.AddDays(1))
        {
            if (await _app.Get<IAppointmentService>().FindFreeSlotsAsync(doctorId, date, Ct) is [var slot, ..])
            {
                return slot;
            }
        }
    }

    private static AppointmentEditModel Visit(Guid patient, Guid doctor, TimeSlot slot)
        => new() { PatientId = patient, DoctorId = doctor, StartAt = slot.StartAt, EndAt = slot.EndAt };

    [Fact]
    public async Task A_doctor_sees_and_changes_only_the_own_appointments()
    {
        var appointments = _app.Get<IAppointmentService>();
        var own = (await SignInAsync(SeedCredentials.CardiologyUsername)).DoctorId!.Value;
        await SignInAsync(SeedCredentials.ReceptionUsername);
        var colleague = (await _app.Get<IDoctorService>().ListAsync(Ct)).First(d => d.Id != own).Id;
        var patient = (await _app.Get<IPatientService>().SearchAsync("Mehmet Kaya", cancellationToken: Ct))[0].Id;
        var slot = await FreeSlotAsync(colleague, 170);
        var model = Visit(patient, colleague, slot);
        model.Id = await appointments.SaveAsync(model, Ct);
        var booked = (await appointments.GetCalendarAsync(slot.StartAt, slot.EndAt, [colleague], Ct)).Single();
        model.Version = booked.Version;

        await SignInAsync(SeedCredentials.CardiologyUsername);
        Assert.DoesNotContain(await appointments.GetCalendarAsync(slot.StartAt, slot.EndAt, [colleague], Ct), a => a.DoctorId != own);
        Assert.DoesNotContain(await appointments.GetCalendarAsync(slot.StartAt, slot.EndAt, cancellationToken: Ct), a => a.DoctorId != own);
        await Assert.ThrowsAsync<AccessDeniedException>(() => appointments.CancelAsync(booked.Id, "x", Ct));
        await Assert.ThrowsAsync<AccessDeniedException>(() => appointments.ConfirmAsync(booked.Id, Ct));
        await Assert.ThrowsAsync<AccessDeniedException>(() => appointments.SaveAsync(model, Ct));
    }

    [Fact]
    public async Task A_doctor_books_and_refers_only_patients_they_have_examined()
    {
        var appointments = _app.Get<IAppointmentService>();
        await SignInAsync(SeedCredentials.ReceptionUsername);
        var patient = await _app.Get<IPatientService>().SaveAsync(
            new PatientEditModel
            {
                FirstName = "Yönlendirme",
                LastName = "Sınaması",
                NationalId = NationalIdNumber.Complete("300000077"),
                BirthDate = new DateOnly(1980, 1, 1),
            }, Ct);

        var own = (await SignInAsync(SeedCredentials.CardiologyUsername)).DoctorId!.Value;
        var colleague = (await _app.Get<IDoctorService>().ListAsync(Ct)).First(d => d.Id != own).Id;
        var slot = await FreeSlotAsync(colleague, 180);
        var followUp = await FreeSlotAsync(own, 190);
        var refused = await Assert.ThrowsAsync<AccessDeniedException>(
            () => appointments.SaveAsync(Visit(patient, colleague, slot), Ct));
        Assert.Contains("hasta kabul", refused.Message, StringComparison.Ordinal);

        await _app.Get<ITreatmentService>().OpenWalkInConsultationAsync(patient, Ct);
        var referral = await appointments.SaveAsync(Visit(patient, colleague, slot), Ct);
        var mine = Visit(patient, own, followUp);
        mine.Id = await appointments.SaveAsync(mine, Ct);

        // The referral belongs to the colleague from now on, and an own appointment is not handed over by editing it.
        await Assert.ThrowsAsync<AccessDeniedException>(() => appointments.CancelAsync(referral, "x", Ct));
        mine.Version = (await appointments.GetCalendarAsync(followUp.StartAt, followUp.EndAt, cancellationToken: Ct)).Single().Version;
        mine.DoctorId = colleague;
        await Assert.ThrowsAsync<AccessDeniedException>(() => appointments.SaveAsync(mine, Ct));
        await appointments.CancelAsync(mine.Id.Value, "Hasta isteği", Ct);
    }

    [Fact]
    public async Task An_older_password_hash_is_renewed_at_sign_in()
    {
        // 1,000 rounds of the same algorithm, as an old account would have it.
        var salt = new byte[16];
        var key = System.Security.Cryptography.Rfc2898DeriveBytes.Pbkdf2(
            PostgresFixture.DemoPassword, salt, 1_000, System.Security.Cryptography.HashAlgorithmName.SHA256, 32);
        var old = $"PBKDF2-SHA256$1000${Convert.ToBase64String(salt)}${Convert.ToBase64String(key)}";
        Assert.True(PasswordHasher.NeedsRehash(old));

        await using (var context = await _app.CreateContextAsync(Ct))
        {
            await context.UserAccounts.Where(u => u.Username == SeedCredentials.CardiologyUsername)
                .ExecuteUpdateAsync(s => s.SetProperty(u => u.PasswordHash, old), Ct);
        }

        await SignInAsync(SeedCredentials.CardiologyUsername);
        await using (var context = await _app.CreateContextAsync(Ct))
        {
            var stored = (await context.UserAccounts.SingleAsync(u => u.Username == SeedCredentials.CardiologyUsername, Ct)).PasswordHash;
            Assert.False(PasswordHasher.NeedsRehash(stored));
            Assert.True(PasswordHasher.Verify(PostgresFixture.DemoPassword, stored));
        }
    }

    [Fact]
    public async Task The_idle_lock_opens_only_with_the_users_own_password()
    {
        var authentication = _app.Get<IAuthenticationService>();
        await SignInAsync(SeedCredentials.ReceptionUsername);
        await Assert.ThrowsAsync<DomainException>(() => authentication.ConfirmPasswordAsync("Yanlis-1234", Ct));
        await authentication.ConfirmPasswordAsync(PostgresFixture.DemoPassword, Ct);
        authentication.SignOut();
        await Assert.ThrowsAsync<AccessDeniedException>(
            () => authentication.ConfirmPasswordAsync(PostgresFixture.DemoPassword, Ct));
    }

    [Fact]
    public async Task A_live_suggestion_becomes_a_report_only_when_the_doctor_opens_it()
    {
        await SignInAsync(SeedCredentials.InternalMedicineUsername);
        var ai = _app.Get<IAIAnalysisService>();
        var reports = _app.Get<IAiReportService>();
        var patient = (await _app.Get<IPatientService>().SearchAsync("Mehmet Kaya", cancellationToken: Ct))[0].Id;
        var record = await _app.Get<ITreatmentService>().OpenWalkInConsultationAsync(patient, Ct);
        const string note = "Üç gündür öksürük ve ateş var, boğaz ağrısı eşlik ediyor.";

        var before = (await reports.ListAsync(patient, Ct)).Count;
        var suggestion = await ai.SuggestFromNoteAsync(record, note, Ct);
        Assert.Equal(before, (await reports.ListAsync(patient, Ct)).Count);

        var kept = await ai.KeepSuggestionAsync(record, note, suggestion, Ct);
        Assert.Contains(await reports.ListAsync(patient, Ct), r => r.Id == kept.ReportId && r.CanReview);
    }

    [Fact]
    public async Task Another_doctors_patient_report_without_a_record_cannot_be_approved()
    {
        await using var context = await _app.CreateContextAsync(Ct);
        var report = await context.AiAnalysisReports.FirstAsync(r => r.TreatmentId == null, Ct);
        // A doctor who has just been hired shares neither a record nor an appointment with the patient.
        var stranger = new UserSession(Guid.NewGuid(), "yeni", "Yeni Hekim", UserRole.Doctor, Guid.NewGuid(), null);
        _app.Get<UserSessionContext>().SignIn(stranger);

        var reports = _app.Get<IAiReportService>();
        await Assert.ThrowsAsync<AccessDeniedException>(() => reports.MarkReviewedAsync(report.Id, Ct));
        Assert.All(await reports.ListAsync(report.PatientId, Ct), r => Assert.False(r.CanReview));
    }
}
