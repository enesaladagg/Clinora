using Clinora.Business.Security;
using Clinora.DataAccess.UnitOfWork;
using Clinora.Entities.Clinical;
using Clinora.Entities.Common;
using Clinora.Entities.Enums;
using Clinora.Entities.Exceptions;
using Clinora.Entities.Organization;
using Clinora.Entities.People;
using Clinora.Entities.Scheduling;

namespace Clinora.Business.Services;

public sealed record NamedCount(string Name, int Count);

public sealed record DailyCount(DateOnly Date, int Count);

/// <summary>Clinic wide figures of a date range. Contains no patient data.</summary>
public sealed record DashboardSnapshot(
    int TotalPatients,
    int TodayAppointments,
    int PeriodAppointments,
    int ActiveTherapyPlans,
    int OccupancyPercent,
    int PlanCompletionPercent,
    int SessionAttendancePercent,
    int NoShowPercent,
    IReadOnlyList<NamedCount> ByDepartment,
    IReadOnlyList<DailyCount> ByDay,
    IReadOnlyList<(TreatmentStatus Status, int Count)> TherapyPlanStatuses);

public interface IDashboardService
{
    Task<DashboardSnapshot> GetAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken = default);
}

/// <summary>The definitions behind the figures.</summary>
internal static class DashboardCalculator
{
    public static int Percent(int part, int whole)
        => whole <= 0 ? 0 : (int)Math.Min(100, Math.Round(part * 100.0 / whole, MidpointRounding.AwayFromZero));

    /// <summary>Minutes the doctors are scheduled to work between two dates, inclusive.</summary>
    public static int WorkingMinutes(IReadOnlyCollection<DoctorWorkingHour> hours, DateOnly from, DateOnly to)
    {
        var perDay = hours
            .GroupBy(h => h.DayOfWeek)
            .ToDictionary(g => g.Key, g => g.Sum(h => (int)(h.EndTime - h.StartTime).TotalMinutes));

        var total = 0;
        for (var date = from; date <= to; date = date.AddDays(1))
        {
            total += perDay.GetValueOrDefault(date.DayOfWeek);
        }

        return total;
    }
}

internal sealed class DashboardService : IDashboardService
{
    private const int MaxDays = 366;

    private readonly IUnitOfWorkFactory _unitOfWork;
    private readonly IUserSessionContext _session;
    private readonly TimeProvider _timeProvider;

    public DashboardService(IUnitOfWorkFactory unitOfWork, IUserSessionContext session, TimeProvider timeProvider)
    {
        _unitOfWork = unitOfWork;
        _session = session;
        _timeProvider = timeProvider;
    }

    public async Task<DashboardSnapshot> GetAsync(
        DateOnly from, DateOnly to, CancellationToken cancellationToken = default)
    {
        _session.Demand(Permission.ViewDashboard);
        if (to < from || to.DayNumber - from.DayNumber >= MaxDays)
        {
            throw new DomainException("Tarih aralığı geçersiz (en fazla bir yıl).");
        }

        await using var work = await _unitOfWork.CreateAsync(cancellationToken);
        var fromUtc = ClinicTime.ToUtc(from, TimeOnly.MinValue);
        var toUtc = ClinicTime.ToUtc(to.AddDays(1), TimeOnly.MinValue);
        var today = ClinicTime.Today(_timeProvider);
        var todayUtc = ClinicTime.ToUtc(today, TimeOnly.MinValue);

        var appointments = await work.Appointments.ListAsync(
            a => a.StartAt >= fromUtc && a.StartAt < toUtc, cancellationToken);
        var todayCount = await work.Appointments.CountAsync(
            a => a.StartAt >= todayUtc && a.StartAt < todayUtc.AddDays(1)
                && a.Status != AppointmentStatus.Cancelled && a.Status != AppointmentStatus.NoShow,
            cancellationToken);
        var doctors = await work.Repository<Doctor>().ListWithAsync(null, cancellationToken, d => d.Department);
        var hours = await work.Repository<DoctorWorkingHour>().ListAsync(cancellationToken: cancellationToken);
        var plans = (await work.ClinicalRecords.ListWithAsync(
                r => r is MultiSessionTherapyPlan, cancellationToken, r => ((MultiSessionTherapyPlan)r).Sessions))
            .Cast<MultiSessionTherapyPlan>()
            .ToList();

        var departmentOf = doctors.ToDictionary(d => d.Id, d => d.Department?.Name ?? string.Empty);
        var held = appointments.Where(a => a.BlocksSlot).ToList();
        var bookedMinutes = held.Sum(a => (int)(a.EndAt - a.StartAt).TotalMinutes);

        var sessions = plans.SelectMany(p => p.Sessions)
            .Where(s => s.PlannedAt >= fromUtc && s.PlannedAt < toUtc)
            .ToList();
        var attended = sessions.Count(s => s.Status == SessionStatus.Completed);
        var missed = sessions.Count(s => s.Status == SessionStatus.Missed);
        var completedPlans = plans.Count(p => p.Status == TreatmentStatus.Completed);
        var cancelledPlans = plans.Count(p => p.Status == TreatmentStatus.Cancelled);

        return new DashboardSnapshot(
            TotalPatients: await work.Patients.CountAsync(cancellationToken: cancellationToken),
            TodayAppointments: todayCount,
            PeriodAppointments: held.Count,
            ActiveTherapyPlans: plans.Count(p => p.Status == TreatmentStatus.InProgress),
            OccupancyPercent: DashboardCalculator.Percent(
                bookedMinutes, DashboardCalculator.WorkingMinutes(hours, from, to)),
            PlanCompletionPercent: DashboardCalculator.Percent(completedPlans, completedPlans + cancelledPlans),
            SessionAttendancePercent: DashboardCalculator.Percent(attended, attended + missed),
            NoShowPercent: DashboardCalculator.Percent(
                appointments.Count(a => a.Status == AppointmentStatus.NoShow),
                appointments.Count(a => a.Status is AppointmentStatus.Completed or AppointmentStatus.NoShow)),
            ByDepartment: held
                .GroupBy(a => departmentOf.GetValueOrDefault(a.DoctorId, string.Empty))
                .Select(g => new NamedCount(g.Key, g.Count()))
                .OrderByDescending(c => c.Count)
                .ToList(),
            ByDay: held
                .GroupBy(a => DateOnly.FromDateTime(ClinicTime.ToLocal(a.StartAt)))
                .Select(g => new DailyCount(g.Key, g.Count()))
                .OrderBy(c => c.Date)
                .ToList(),
            TherapyPlanStatuses: plans
                .GroupBy(p => p.Status)
                .OrderBy(g => g.Key)
                .Select(g => (g.Key, g.Count()))
                .ToList());
    }
}
