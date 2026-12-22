using Clinora.Entities.Common;
using Clinora.Entities.Enums;
using Clinora.Entities.Exceptions;
using Clinora.Entities.People;

namespace Clinora.Entities.Scheduling;

/// <summary>A booked time slot. Times are UTC and the interval is half open: [start, end).</summary>
public sealed class Appointment : BaseEntity
{
    private static readonly Dictionary<AppointmentStatus, AppointmentStatus[]> AllowedTransitions = new()
    {
        [AppointmentStatus.Scheduled] =
            [AppointmentStatus.Confirmed, AppointmentStatus.CheckedIn, AppointmentStatus.Cancelled, AppointmentStatus.NoShow],
        [AppointmentStatus.Confirmed] =
            [AppointmentStatus.CheckedIn, AppointmentStatus.Cancelled, AppointmentStatus.NoShow],
        [AppointmentStatus.CheckedIn] = [AppointmentStatus.Completed, AppointmentStatus.Cancelled],
        [AppointmentStatus.Completed] = [],
        [AppointmentStatus.Cancelled] = [],
        [AppointmentStatus.NoShow] = [],
    };

    public Appointment(
        Guid patientId, Guid doctorId, DateTime startAtUtc, DateTime endAtUtc, AppointmentType type, string? reason = null)
    {
        PatientId = patientId;
        DoctorId = doctorId;
        Type = type;
        Reason = reason;
        SetInterval(startAtUtc, endAtUtc);
    }

    private Appointment()
    {
    }

    public Guid PatientId { get; set; }

    public Patient? Patient { get; set; }

    public Guid DoctorId { get; set; }

    public Doctor? Doctor { get; set; }

    public DateTime StartAt { get; private set; }

    public DateTime EndAt { get; private set; }

    public AppointmentStatus Status { get; private set; } = AppointmentStatus.Scheduled;

    public AppointmentType Type { get; set; }

    public string? Reason { get; set; }

    public string? CancellationReason { get; private set; }

    /// <summary>True when the appointment occupies its time slot.</summary>
    public bool BlocksSlot => Status is not (AppointmentStatus.Cancelled or AppointmentStatus.NoShow);

    public bool CanReschedule => Status is AppointmentStatus.Scheduled or AppointmentStatus.Confirmed;

    public void Reschedule(DateTime startAtUtc, DateTime endAtUtc)
    {
        if (!CanReschedule)
        {
            throw new InvalidStateTransitionException("Yalnızca planlanmış veya onaylanmış randevular taşınabilir.");
        }

        SetInterval(startAtUtc, endAtUtc);
    }

    public void Confirm() => TransitionTo(AppointmentStatus.Confirmed);

    public void CheckIn() => TransitionTo(AppointmentStatus.CheckedIn);

    public void Complete() => TransitionTo(AppointmentStatus.Completed);

    public void MarkNoShow() => TransitionTo(AppointmentStatus.NoShow);

    public void Cancel(string reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new DomainException("İptal gerekçesi zorunludur.");
        }

        TransitionTo(AppointmentStatus.Cancelled);
        CancellationReason = reason.Trim();
    }

    private void TransitionTo(AppointmentStatus next)
    {
        if (!AllowedTransitions[Status].Contains(next))
        {
            throw new InvalidStateTransitionException($"Durumu \"{Name(Status)}\" olan randevu \"{Name(next)}\" yapılamaz.");
        }

        Status = next;
    }

    private static string Name(AppointmentStatus status) => status switch
    {
        AppointmentStatus.Scheduled => "Planlandı",
        AppointmentStatus.Confirmed => "Onaylandı",
        AppointmentStatus.CheckedIn => "Geldi",
        AppointmentStatus.Completed => "Tamamlandı",
        AppointmentStatus.Cancelled => "İptal",
        _ => "Gelmedi",
    };

    private void SetInterval(DateTime startAtUtc, DateTime endAtUtc)
    {
        if (startAtUtc.Kind != DateTimeKind.Utc || endAtUtc.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException("Appointment times must be UTC.", nameof(startAtUtc));
        }

        if (endAtUtc <= startAtUtc)
        {
            throw new DomainException("Randevu bitiş saati başlangıçtan sonra olmalıdır.");
        }

        StartAt = startAtUtc;
        EndAt = endAtUtc;
    }
}
