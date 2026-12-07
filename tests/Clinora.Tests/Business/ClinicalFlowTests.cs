using Clinora.Business.Common;
using Clinora.Business.Dtos;
using Clinora.Business.Services;
using Clinora.DataAccess.Seed;
using Clinora.Entities.Common;
using Clinora.Entities.Enums;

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
        await authentication.SignInAsync(SeedCredentials.InternalMedicineUsername, SeedCredentials.DemoPassword, Ct);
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

        await authentication.SignInAsync(SeedCredentials.AdminUsername, SeedCredentials.DemoPassword, Ct);
        await Assert.ThrowsAsync<AccessDeniedException>(() => treatments.OpenWalkInConsultationAsync(patient, Ct));
    }

    [Fact]
    public async Task Calendar_entry_leads_to_its_therapy_plan()
    {
        await _app.Get<IAuthenticationService>()
            .SignInAsync(SeedCredentials.PhysiotherapyUsername, SeedCredentials.DemoPassword, Ct);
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
