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

public sealed record NamedCount(string Name, int Count, int? ColorArgb = null);

public sealed record DailyCount(DateOnly Date, int Count);

/// <summary>
/// Figures of a date range. Contains no patient data. A doctor sees only their own work
/// (<see cref="IsPersonal"/>); the department split is then replaced by appointment types.
/// </summary>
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
    IReadOnlyList<(TreatmentStatus Status, int Count)> TherapyPlanStatuses,
    bool IsPersonal = false,
    IReadOnlyList<(AppointmentType Type, int Count)>? ByType = null,
    bool HasWorkingHours = true,
    bool HasClosedPlans = true,
    bool HasSessions = true);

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
        var session = _session.Demand(Permission.ViewDashboard);
        // A doctor's panel is about their own patients and appointments, not the whole clinic.
        var doctorId = session.DoctorId;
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
            a => a.StartAt >= fromUtc && a.StartAt < toUtc && (doctorId == null || a.DoctorId == doctorId),
            cancellationToken);
        var todayCount = await work.Appointments.CountAsync(
            a => a.StartAt >= todayUtc && a.StartAt < todayUtc.AddDays(1)
                && a.Status != AppointmentStatus.Cancelled
                && (doctorId == null || a.DoctorId == doctorId),
            cancellationToken);
        var doctors = await work.Repository<Doctor>().ListWithAsync(null, cancellationToken, d => d.Department);
        var hours = await work.Repository<DoctorWorkingHour>().ListAsync(
            h => doctorId == null || h.DoctorId == doctorId, cancellationToken);
        var plans = (await work.ClinicalRecords.ListWithAsync(
                r => r is MultiSessionTherapyPlan && (doctorId == null || r.DoctorId == doctorId),
                cancellationToken, r => ((MultiSessionTherapyPlan)r).Sessions))
            .Cast<MultiSessionTherapyPlan>()
            .ToList();
        var patientCount = doctorId is { } own
            ? await OwnPatientCountAsync(work, own, cancellationToken)
            : await work.Patients.CountAsync(cancellationToken: cancellationToken);

        // Each doctor carries a copy of the department, so the figures are grouped by its id.
        var departmentOf = doctors.ToDictionary(d => d.Id, d => d.DepartmentId);
        var departments = doctors.Select(d => d.Department).OfType<Department>().DistinctBy(d => d.Id).ToDictionary(d => d.Id);
        var held = appointments.Where(a => a.BlocksSlot).ToList();
        // Counted like the list of the day: a patient who did not come still had an appointment.
        var booked = appointments.Where(a => a.Status != AppointmentStatus.Cancelled).ToList();
        var bookedMinutes = held.Sum(a => (int)(a.EndAt - a.StartAt).TotalMinutes);

        var sessions = plans.SelectMany(p => p.Sessions)
            .Where(s => s.PlannedAt >= fromUtc && s.PlannedAt < toUtc)
            .ToList();
        var attended = sessions.Count(s => s.Status == SessionStatus.Completed);
        var missed = sessions.Count(s => s.Status == SessionStatus.Missed);
        // A plan belongs to the period when it was worked on in it: a session, its start or its end.
        bool InPeriod(DateTime? at) => at >= fromUtc && at < toUtc;
        var periodPlans = plans
            .Where(p => InPeriod(p.StartedAt ?? p.CreatedAt) || InPeriod(p.CompletedAt) || p.Sessions.Any(s => InPeriod(s.PlannedAt)))
            .ToList();
        var completedPlans = periodPlans.Count(p => p.Status == TreatmentStatus.Completed);
        var cancelledPlans = periodPlans.Count(p => p.Status == TreatmentStatus.Cancelled);

        return new DashboardSnapshot(
            TotalPatients: patientCount,
            TodayAppointments: todayCount,
            PeriodAppointments: booked.Count,
            ActiveTherapyPlans: plans.Count(p => p.Status == TreatmentStatus.InProgress),
            OccupancyPercent: DashboardCalculator.Percent(
                bookedMinutes, DashboardCalculator.WorkingMinutes(hours, from, to)),
            PlanCompletionPercent: DashboardCalculator.Percent(completedPlans, completedPlans + cancelledPlans),
            SessionAttendancePercent: DashboardCalculator.Percent(attended, attended + missed),
            NoShowPercent: DashboardCalculator.Percent(
                appointments.Count(a => a.Status == AppointmentStatus.NoShow),
                appointments.Count(a => a.Status is AppointmentStatus.Completed or AppointmentStatus.NoShow)),
            ByDepartment: booked
                .GroupBy(a => departmentOf.GetValueOrDefault(a.DoctorId))
                .Select(g => departments.TryGetValue(g.Key, out var department)
                    ? new NamedCount(department.Name, g.Count(), department.ColorArgb)
                    : new NamedCount(string.Empty, g.Count()))
                .OrderByDescending(c => c.Count)
                .ToList(),
            ByDay: EveryDay(from, to, booked),
            TherapyPlanStatuses: periodPlans
                .GroupBy(p => p.Status)
                .OrderBy(g => g.Key)
                .Select(g => (g.Key, g.Count()))
                .ToList(),
            IsPersonal: doctorId is not null,
            // Without anything to measure a rate is unknown, not zero.
            HasWorkingHours: DashboardCalculator.WorkingMinutes(hours, from, to) > 0,
            HasClosedPlans: completedPlans + cancelledPlans > 0,
            HasSessions: attended + missed > 0,
            ByType: booked
                .GroupBy(a => a.Type)
                .OrderBy(g => g.Key)
                .Select(g => (g.Key, g.Count()))
                .ToList());
    }

    /// <summary>Days without a visit are part of the picture: left out, a gap would look like a busy week.</summary>
    private static List<DailyCount> EveryDay(DateOnly from, DateOnly to, IEnumerable<Appointment> booked)
    {
        var counts = booked
            .GroupBy(a => DateOnly.FromDateTime(ClinicTime.ToLocal(a.StartAt)))
            .ToDictionary(g => g.Key, g => g.Count());
        return Enumerable.Range(0, to.DayNumber - from.DayNumber + 1)
            .Select(i => from.AddDays(i))
            .Select(date => new DailyCount(date, counts.GetValueOrDefault(date)))
            .ToList();
    }

    // A patient is a doctor's own once they share an appointment or a clinical record.
    private static async Task<int> OwnPatientCountAsync(IUnitOfWork work, Guid doctorId, CancellationToken cancellationToken)
    {
        var booked = await work.Appointments.ListAsync(a => a.DoctorId == doctorId, cancellationToken);
        var treated = await work.ClinicalRecords.ListAsync(r => r.DoctorId == doctorId, cancellationToken);
        return booked.Select(a => a.PatientId).Concat(treated.Select(r => r.PatientId)).Distinct().Count();
    }
}
