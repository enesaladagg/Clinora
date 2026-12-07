using Clinora.DataAccess.UnitOfWork;
using Clinora.Entities.Exceptions;
using Clinora.Entities.Organization;

namespace Clinora.Business.Scheduling;

public enum ConflictKind
{
    InPast,
    OutsideWorkingHours,
    DoctorBusy,
    PatientBusy,
}

public sealed record AppointmentConflict(ConflictKind Kind, string Message);

/// <summary>
/// Explains why a slot cannot be booked. The database exclusion constraints remain the final
/// guarantee against concurrent bookings.
/// </summary>
internal sealed class AppointmentConflictDetector
{
    /// <summary>Allows registering a walk-in patient a few minutes after the slot started.</summary>
    private static readonly TimeSpan PastTolerance = TimeSpan.FromMinutes(15);

    private readonly TimeProvider _timeProvider;

    public AppointmentConflictDetector(TimeProvider timeProvider) => _timeProvider = timeProvider;

    public async Task<IReadOnlyList<AppointmentConflict>> CheckAsync(
        IUnitOfWork work,
        Guid doctorId,
        Guid patientId,
        DateTime startUtc,
        DateTime endUtc,
        Guid? excludedAppointmentId,
        CancellationToken cancellationToken)
    {
        var conflicts = new List<AppointmentConflict>();

        if (startUtc < _timeProvider.GetUtcNow().UtcDateTime - PastTolerance)
        {
            conflicts.Add(new(ConflictKind.InPast, "Geçmiş bir saate randevu verilemez."));
        }

        var hours = await work.Repository<DoctorWorkingHour>()
            .ListAsync(h => h.DoctorId == doctorId, cancellationToken);
        if (!SchedulingRules.IsWithinWorkingHours(hours, startUtc, endUtc))
        {
            conflicts.Add(new(ConflictKind.OutsideWorkingHours, "Seçilen saat doktorun çalışma saatleri dışında."));
        }

        if (await work.Appointments.HasDoctorOverlapAsync(
                doctorId, startUtc, endUtc, excludedAppointmentId, cancellationToken))
        {
            conflicts.Add(new(ConflictKind.DoctorBusy, "Doktorun bu saatte başka bir randevusu var."));
        }

        if (await work.Appointments.HasPatientOverlapAsync(
                patientId, startUtc, endUtc, excludedAppointmentId, cancellationToken))
        {
            conflicts.Add(new(ConflictKind.PatientBusy, "Hastanın bu saatte başka bir randevusu var."));
        }

        return conflicts;
    }

    public async Task EnsureBookableAsync(
        IUnitOfWork work,
        Guid doctorId,
        Guid patientId,
        DateTime startUtc,
        DateTime endUtc,
        Guid? excludedAppointmentId,
        CancellationToken cancellationToken)
    {
        var conflicts = await CheckAsync(
            work, doctorId, patientId, startUtc, endUtc, excludedAppointmentId, cancellationToken);
        if (conflicts.Count > 0)
        {
            throw new DomainException(string.Join(Environment.NewLine, conflicts.Select(c => c.Message)));
        }
    }
}
