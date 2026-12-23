using Clinora.Business.Common;
using Clinora.Business.Dtos;
using Clinora.Business.Services;
using Clinora.DataAccess.Seed;
using Clinora.Entities.Common;
using Clinora.Entities.Exceptions;
using Clinora.Entities.Organization;
using Clinora.Tests.Persistence;

namespace Clinora.Tests.Business;

public sealed class DashboardTests : IClassFixture<BusinessFixture>
{
    private readonly BusinessFixture _app;

    public DashboardTests(BusinessFixture app) => _app = app;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public void Working_minutes_follow_the_weekly_pattern()
    {
        DoctorWorkingHour[] hours =
        [
            new() { DayOfWeek = DayOfWeek.Monday, StartTime = new(9, 0), EndTime = new(12, 0) },
            new() { DayOfWeek = DayOfWeek.Tuesday, StartTime = new(13, 0), EndTime = new(14, 30) },
        ];

        // Monday 1 March 2027 to Monday 8 March 2027: two Mondays and one Tuesday.
        Assert.Equal(450, DashboardCalculator.WorkingMinutes(hours, new(2027, 3, 1), new(2027, 3, 8)));
        Assert.Equal(0, DashboardCalculator.Percent(5, 0));
        Assert.Equal(100, DashboardCalculator.Percent(7, 5));
        Assert.Equal(67, DashboardCalculator.Percent(2, 3));
    }

    [Fact]
    public async Task Contraindicated_procedures_are_refused_or_need_a_reason()
    {
        await _app.Get<IAuthenticationService>()
            .SignInAsync(SeedCredentials.PhysiotherapyUsername, PostgresFixture.DemoPassword, Ct);
        var treatments = _app.Get<ITreatmentService>();
        var patients = _app.Get<IPatientService>();

        async Task<Guid> PlanAsync(string name)
        {
            var patient = (await patients.SearchAsync(name, cancellationToken: Ct))[0].Id;
            var plan = await treatments.CreateTherapyPlanAsync(
                new TherapyPlanModel { PatientId = patient, PlannedSessionCount = 2, TherapyGoal = "Sınama" }, Ct);
            await treatments.StartAsync(plan, Ct);
            return plan;
        }

        var date = ClinicTime.Today(TimeProvider.System).AddDays(100);
        while (date.DayOfWeek != DayOfWeek.Wednesday)
        {
            date = date.AddDays(1);
        }

        // Pacemaker: electrotherapy is refused even with a reason, exercise is fine.
        var session = new SessionScheduleModel
        {
            TreatmentId = await PlanAsync("Ali Çelik"),
            StartAt = ClinicTime.ToUtc(date, new TimeOnly(9, 0)),
            ProcedureName = "TENS ve sıcak uygulama",
            RiskAcknowledgementReason = "yine de",
        };
        var refused = await Assert.ThrowsAsync<DomainException>(() => treatments.ScheduleSessionAsync(session, Ct));
        Assert.Contains("Kalp pili", refused.Message, StringComparison.Ordinal);
        session.ProcedureName = "Egzersiz tedavisi";
        await treatments.ScheduleSessionAsync(session, Ct);

        // Warfarin user: a surgical procedure is allowed only with a written reason.
        var surgery = new SessionScheduleModel
        {
            TreatmentId = await PlanAsync("Fatma Demir"),
            StartAt = ClinicTime.ToUtc(date, new TimeOnly(11, 0)),
            ProcedureName = "Diş çekimi",
        };
        await Assert.ThrowsAsync<RiskAcknowledgementRequiredException>(() => treatments.ScheduleSessionAsync(surgery, Ct));
        surgery.RiskAcknowledgementReason = "INR kontrol edildi";
        await treatments.ScheduleSessionAsync(surgery, Ct);

        // The reason is clinical: it is kept on the session, not on the appointment the front desk sees.
        var planned = (await treatments.GetAsync(surgery.TreatmentId, Ct)).Sessions.Single();
        Assert.Equal("INR kontrol edildi", planned.RiskAcknowledgementReason);
        var booked = (await _app.Get<IAppointmentService>().GetCalendarAsync(
            surgery.StartAt, surgery.StartAt.AddMinutes(1), cancellationToken: Ct)).Single(a => a.StartAt == surgery.StartAt && a.Type == Clinora.Entities.Enums.AppointmentType.TherapySession);
        Assert.Equal("Diş çekimi", booked.Reason);
    }

    [Fact]
    public async Task Therapy_plans_are_offered_only_where_they_can_be_opened()
    {
        var authentication = _app.Get<IAuthenticationService>();
        var treatments = _app.Get<ITreatmentService>();
        foreach (var (user, expected) in new[]
                 {
                     (SeedCredentials.PhysiotherapyUsername, true), (SeedCredentials.InternalMedicineUsername, false),
                     (SeedCredentials.AdminUsername, false),
                 })
        {
            await authentication.SignInAsync(user, PostgresFixture.DemoPassword, Ct);
            Assert.Equal(expected, await treatments.CanCreateTherapyPlanAsync(Ct));
            authentication.SignOut();
        }
    }

    [Fact]
    public async Task Snapshot_summarises_the_seeded_clinic_for_permitted_roles()
    {
        var authentication = _app.Get<IAuthenticationService>();
        var dashboard = _app.Get<IDashboardService>();
        var today = ClinicTime.Today(TimeProvider.System);

        await authentication.SignInAsync(SeedCredentials.AdminUsername, PostgresFixture.DemoPassword, Ct);
        var snapshot = await dashboard.GetAsync(today.AddDays(-30), today.AddDays(7), Ct);

        Assert.True(snapshot.TotalPatients >= 40);
        Assert.True(snapshot.PeriodAppointments > 50);
        Assert.InRange(snapshot.OccupancyPercent, 1, 100);
        Assert.InRange(snapshot.PlanCompletionPercent, 50, 100);
        Assert.InRange(snapshot.SessionAttendancePercent, 50, 100);
        Assert.Equal(snapshot.PeriodAppointments, snapshot.ByDepartment.Sum(d => d.Count));
        Assert.Equal(snapshot.PeriodAppointments, snapshot.ByDay.Sum(d => d.Count));
        // Every day of the range is there, also the empty ones, and the colours are those of the departments.
        Assert.Equal(38, snapshot.ByDay.Count);
        Assert.All(snapshot.ByDepartment, d => Assert.NotNull(d.ColorArgb));
        Assert.Equal(snapshot.ByDepartment.Count, snapshot.ByDepartment.Select(d => d.Name).Distinct().Count());
        // The seed keeps several plans running around today; older ones stay outside the range.
        Assert.True(snapshot.TherapyPlanStatuses.Sum(s => s.Count) >= 6);

        // Plans follow the chosen dates too: nothing happened in the clinic five years ago.
        var past = await dashboard.GetAsync(today.AddYears(-5), today.AddYears(-5).AddDays(7), Ct);
        Assert.Empty(past.TherapyPlanStatuses);
        Assert.False(past.HasClosedPlans);

        await Assert.ThrowsAsync<DomainException>(() => dashboard.GetAsync(today, today.AddDays(-1), Ct));

        await authentication.SignInAsync(SeedCredentials.ReceptionUsername, PostgresFixture.DemoPassword, Ct);
        await Assert.ThrowsAsync<AccessDeniedException>(() => dashboard.GetAsync(today, today, Ct));
    }

    [Fact]
    public async Task A_doctor_sees_only_their_own_work()
    {
        var authentication = _app.Get<IAuthenticationService>();
        var dashboard = _app.Get<IDashboardService>();
        var today = ClinicTime.Today(TimeProvider.System);

        await authentication.SignInAsync(SeedCredentials.AdminUsername, PostgresFixture.DemoPassword, Ct);
        var clinic = await dashboard.GetAsync(today.AddDays(-30), today.AddDays(7), Ct);
        await authentication.SignInAsync(SeedCredentials.InternalMedicineUsername, PostgresFixture.DemoPassword, Ct);
        var own = await dashboard.GetAsync(today.AddDays(-30), today.AddDays(7), Ct);

        Assert.False(clinic.IsPersonal);
        Assert.True(own.IsPersonal);
        Assert.InRange(own.PeriodAppointments, 1, clinic.PeriodAppointments - 1);
        Assert.InRange(own.TotalPatients, 1, clinic.TotalPatients - 1);
        Assert.True(own.TodayAppointments <= clinic.TodayAppointments);
        Assert.Equal(own.PeriodAppointments, own.ByType!.Sum(t => t.Count));
    }
}

