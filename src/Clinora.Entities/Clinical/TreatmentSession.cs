using Clinora.Entities.Common;
using Clinora.Entities.Enums;
using Clinora.Entities.Exceptions;
using Clinora.Entities.Scheduling;

namespace Clinora.Entities.Clinical;

/// <summary>One session of a therapy plan. State changes go through the owning plan.</summary>
public sealed class TreatmentSession : BaseEntity
{
    public Guid TreatmentId { get; set; }

    public MultiSessionTherapyPlan? Plan { get; set; }

    public Guid? AppointmentId { get; set; }

    public Appointment? Appointment { get; set; }

    public int SequenceNo { get; set; }

    public SessionStatus Status { get; private set; } = SessionStatus.Planned;

    public string? StatusReason { get; private set; }

    public DateTime PlannedAt { get; set; }

    public DateTime? PerformedAt { get; private set; }

    public string ProcedureName { get; set; } = string.Empty;

    /// <summary>Patient reported pain from 0 (none) to 10 (worst).</summary>
    public int? PainScore { get; private set; }

    public string? Notes { get; private set; }

    /// <summary>The doctor's written reason for going ahead despite a high risk. Clinical, not for the front desk.</summary>
    public string? RiskAcknowledgementReason { get; internal set; }

    internal void Complete(DateTime performedAtUtc, int? painScore, string? notes)
    {
        EnsurePlanned();
        if (painScore is < 0 or > 10)
        {
            throw new DomainException("Ağrı skoru 0 ile 10 arasında olmalıdır.");
        }

        Status = SessionStatus.Completed;
        PerformedAt = performedAtUtc;
        PainScore = painScore;
        Notes = notes;
    }

    internal void MarkMissed()
    {
        EnsurePlanned();
        Status = SessionStatus.Missed;
    }

    internal void Cancel(string reason)
    {
        EnsurePlanned();
        Status = SessionStatus.Cancelled;
        StatusReason = reason;
    }

    private void EnsurePlanned()
    {
        if (Status != SessionStatus.Planned)
        {
            throw new InvalidStateTransitionException("Yalnızca planlanmış durumdaki seans güncellenebilir.");
        }
    }
}
