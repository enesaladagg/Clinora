using Clinora.Business.Common;
using Clinora.Business.Dtos;
using Clinora.Business.Services;
using Clinora.DataAccess.Seed;
using Clinora.Entities.Common;
using Clinora.Entities.Enums;
using Clinora.Entities.Exceptions;
using Clinora.Tests.Persistence;

namespace Clinora.Tests.Business;

public sealed class ClinicalFlowTests : IClassFixture<BusinessFixture>
{
    private readonly BusinessFixture _app;

    public ClinicalFlowTests(BusinessFixture app) => _app = app;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private async Task<Guid> PatientAsync(string name)
        => (await _app.Get<IPatientService>().SearchAsync(name, cancellationToken: Ct))[0].Id;

    [Fact]
    public async Task Walk_in_consultation_shows_the_medical_profile_and_is_reused()
    {
        var authentication = _app.Get<IAuthenticationService>();
        var treatments = _app.Get<ITreatmentService>();
        await authentication.SignInAsync(SeedCredentials.InternalMedicineUsername, PostgresFixture.DemoPassword, Ct);
        var patient = await PatientAsync("Fatma Demir");

        var id = await treatments.OpenWalkInConsultationAsync(patient, Ct);
        Assert.Equal(id, await treatments.OpenWalkInConsultationAsync(patient, Ct));

        var detail = await treatments.GetAsync(id, Ct);
        Assert.Equal(TreatmentStatus.InProgress, detail.Status);
        Assert.Contains("Atriyal fibrilasyon", detail.Profile.ChronicConditions);
        Assert.Contains("Varfarin 5 mg", detail.Profile.CurrentMedications);
        Assert.True(detail.Profile.HasWarnings);

        var allergic = await treatments.GetAsync(
            await treatments.OpenWalkInConsultationAsync(await PatientAsync("Ayşe Yılmaz"), Ct), Ct);
        Assert.Equal(AllergySeverity.Severe, Assert.Single(allergic.Profile.Allergies).Severity);

        await authentication.SignInAsync(SeedCredentials.AdminUsername, PostgresFixture.DemoPassword, Ct);
        await Assert.ThrowsAsync<AccessDeniedException>(() => treatments.OpenWalkInConsultationAsync(patient, Ct));
    }

    [Fact]
    public async Task Patient_summary_covers_earlier_records_and_is_kept_in_the_history()
    {
        var authentication = _app.Get<IAuthenticationService>();
        var treatments = _app.Get<ITreatmentService>();
        var ai = _app.Get<IAIAnalysisService>();
        await authentication.SignInAsync(SeedCredentials.PhysiotherapyUsername, PostgresFixture.DemoPassword, Ct);
        var patient = await PatientAsync("Ayşe Yılmaz");
        await treatments.CreateTherapyPlanAsync(
            new TherapyPlanModel { PatientId = patient, PlannedSessionCount = 2, TherapyGoal = "Özet sınaması" }, Ct);

        await authentication.SignInAsync(SeedCredentials.InternalMedicineUsername, PostgresFixture.DemoPassword, Ct);
        var record = await treatments.OpenWalkInConsultationAsync(patient, Ct);
        var response = await ai.SummarizePatientAsync(record, Ct);

        Assert.True(response.IsOfflineFallback);
        Assert.Contains("Önceki", response.Result.Overview);
        Assert.Contains(response.Result.Highlights, h => h.StartsWith("Alerji: ", StringComparison.Ordinal));
        var stored = (await _app.Get<IAiReportService>().ListAsync(patient, Ct)).Single(r => r.Id == response.ReportId);
        Assert.Equal(AiAnalysisType.Summary, stored.AnalysisType);
        Assert.Equal(response.Result.Overview, stored.Summary!.Overview);
        Assert.Equal(response.Result.Highlights, stored.Summary.Highlights);

        await authentication.SignInAsync(SeedCredentials.PhysiotherapyUsername, PostgresFixture.DemoPassword, Ct);
        await Assert.ThrowsAsync<AccessDeniedException>(() => ai.SummarizePatientAsync(record, Ct));
    }

    [Fact]
    public async Task Users_change_their_own_password_only_with_the_current_one()
    {
        var authentication = _app.Get<IAuthenticationService>();
        const string replacement = "Yeni-Parola-2026";
        await authentication.SignInAsync(SeedCredentials.ReceptionUsername, PostgresFixture.DemoPassword, Ct);

        await Assert.ThrowsAsync<DomainException>(() => authentication.ChangePasswordAsync("yanlis-1234", replacement, Ct));
        await Assert.ThrowsAsync<DomainException>(
            () => authentication.ChangePasswordAsync(PostgresFixture.DemoPassword, "kisa1", Ct));
        await Assert.ThrowsAsync<DomainException>(() => authentication.ChangePasswordAsync(
            PostgresFixture.DemoPassword, PostgresFixture.DemoPassword, Ct));

        await authentication.ChangePasswordAsync(PostgresFixture.DemoPassword, replacement, Ct);
        authentication.SignOut();
        await Assert.ThrowsAsync<AccessDeniedException>(
            () => authentication.ChangePasswordAsync(replacement, PostgresFixture.DemoPassword, Ct));
        await Assert.ThrowsAsync<DomainException>(() => authentication.SignInAsync(
            SeedCredentials.ReceptionUsername, PostgresFixture.DemoPassword, Ct));
        await authentication.SignInAsync(SeedCredentials.ReceptionUsername, replacement, Ct);

        // Five wrong guesses lock the account, even from an open session.
        for (var attempt = 0; attempt < 5; attempt++)
        {
            await Assert.ThrowsAsync<DomainException>(
                () => authentication.ChangePasswordAsync("yanlis-1234", "Baska-Parola-1", Ct));
        }

        var locked = await Assert.ThrowsAsync<DomainException>(
            () => authentication.ChangePasswordAsync(replacement, "Baska-Parola-1", Ct));
        Assert.Contains("Çok sayıda", locked.Message);
    }

    [Fact]
    public async Task Session_appointments_cannot_be_booked_by_hand()
    {
        await _app.Get<IAuthenticationService>()
            .SignInAsync(SeedCredentials.AdminUsername, PostgresFixture.DemoPassword, Ct);
        var doctor = (await _app.Get<IDoctorService>().ListAsync(Ct))[0].Id;
        var day = ClinicTime.Today(TimeProvider.System).AddDays(200);
        while (day.DayOfWeek != DayOfWeek.Tuesday)
        {
            day = day.AddDays(1);
        }

        var start = ClinicTime.ToUtc(day, new TimeOnly(10, 0));
        var model = new AppointmentEditModel
        {
            PatientId = await PatientAsync("Mehmet Kaya"),
            DoctorId = doctor,
            StartAt = start,
            EndAt = start.AddMinutes(20),
            Type = AppointmentType.TherapySession,
        };

        await Assert.ThrowsAsync<DomainException>(() => _app.Get<IAppointmentService>().SaveAsync(model, Ct));

        // A future appointment can neither be attended nor missed yet.
        model.Type = AppointmentType.Consultation;
        var booked = await _app.Get<IAppointmentService>().SaveAsync(model, Ct);
        await Assert.ThrowsAsync<DomainException>(() => _app.Get<IAppointmentService>().CheckInAsync(booked, Ct));
        await Assert.ThrowsAsync<DomainException>(() => _app.Get<IAppointmentService>().MarkNoShowAsync(booked, Ct));
    }

    [Fact]
    public async Task Calendar_entry_leads_to_its_therapy_plan()
    {
        await _app.Get<IAuthenticationService>()
            .SignInAsync(SeedCredentials.PhysiotherapyUsername, PostgresFixture.DemoPassword, Ct);
        var treatments = _app.Get<ITreatmentService>();
        var appointments = _app.Get<IAppointmentService>();

        var plan = await treatments.CreateTherapyPlanAsync(
            new TherapyPlanModel { PatientId = await PatientAsync("Zeynep Şahin"), PlannedSessionCount = 2, TherapyGoal = "Sınama" }, Ct);
        var date = ClinicTime.Today(TimeProvider.System).AddDays(130);
        while (date.DayOfWeek != DayOfWeek.Thursday)
        {
            date = date.AddDays(1);
        }

        var start = ClinicTime.ToUtc(date, new TimeOnly(10, 0));
        await treatments.ScheduleSessionAsync(
            new SessionScheduleModel { TreatmentId = plan, StartAt = start, ProcedureName = "Egzersiz" }, Ct);
        var booked = (await appointments.GetCalendarAsync(start, start.AddMinutes(1), cancellationToken: Ct)).Single();

        Assert.Equal(plan, await treatments.FindByAppointmentAsync(booked.Id, Ct));
        Assert.Null(await treatments.FindByAppointmentAsync(Guid.NewGuid(), Ct));
    }
}
