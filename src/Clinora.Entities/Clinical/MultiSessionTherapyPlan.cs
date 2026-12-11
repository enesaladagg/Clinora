using Clinora.Entities.Enums;
using Clinora.Entities.Exceptions;

namespace Clinora.Entities.Clinical;

/// <summary>
/// A therapy carried out over several sessions. A missed session does not count towards the
/// plan and may be replaced; a session cancelled with a reason does count.
/// The sessions collection must be loaded before calling any member of this type.
/// </summary>
public sealed class MultiSessionTherapyPlan : ClinicalRecord
{
    public const int MaxSessionCount = 60;

    private readonly List<TreatmentSession> _sessions = [];

    public int PlannedSessionCount { get; set; }

    public string? TherapyGoal { get; set; }

    public IReadOnlyCollection<TreatmentSession> Sessions => _sessions;

    public override bool SupportsSuspension => true;

    public override string RecordTypeName => "Seanslı tedavi planı";

    public int CompletedSessionCount => _sessions.Count(s => !s.IsDeleted && s.Status == SessionStatus.Completed);

    private IEnumerable<TreatmentSession> CountedSessions =>
        _sessions.Where(s => !s.IsDeleted && s.Status != SessionStatus.Missed).OrderBy(s => s.SequenceNo);

    public override int GetProgressPercentage()
    {
        if (Status == TreatmentStatus.Completed)
        {
            return 100;
        }

        return PlannedSessionCount <= 0
            ? 0
            : Math.Min(100, CompletedSessionCount * 100 / PlannedSessionCount);
    }

    public override IReadOnlyList<ProcessStep> GetProcessSteps()
    {
        var counted = CountedSessions.ToList();
        var steps = new List<ProcessStep>(PlannedSessionCount);
        var activeAssigned = Status != TreatmentStatus.InProgress;

        for (var index = 0; index < PlannedSessionCount; index++)
        {
            var session = index < counted.Count ? counted[index] : null;
            var state = session?.Status switch
            {
                SessionStatus.Completed => ProcessStepState.Completed,
                SessionStatus.Cancelled => ProcessStepState.Skipped,
                _ => ProcessStepState.Pending,
            };

            if (state == ProcessStepState.Pending && !activeAssigned)
            {
                state = ProcessStepState.Active;
                activeAssigned = true;
            }

            steps.Add(new ProcessStep($"{index + 1}. Seans", session?.ProcedureName, state));
        }

        return steps;
    }

    public TreatmentSession ScheduleSession(
        DateTime plannedAtUtc, string procedureName, Guid? appointmentId = null, string? riskAcknowledgementReason = null)
    {
        EnsureEditable();

        if (!State.AllowsScheduling)
        {
            throw new InvalidStateTransitionException($"\"{State.Caption}\" durumundaki plana seans eklenemez.");
        }

        if (CountedSessions.Count() >= PlannedSessionCount)
        {
            throw new DomainException($"Planlanan {PlannedSessionCount} seansın tamamı zaten oluşturulmuş.");
        }

        var session = new TreatmentSession
        {
            TreatmentId = Id,
            AppointmentId = appointmentId,
            RiskAcknowledgementReason = riskAcknowledgementReason,
            SequenceNo = _sessions.Count == 0 ? 1 : _sessions.Max(s => s.SequenceNo) + 1,
            PlannedAt = plannedAtUtc,
            ProcedureName = procedureName,
        };
        _sessions.Add(session);
        return session;
    }

    public void CompleteSession(Guid sessionId, DateTime performedAtUtc, int? painScore = null, string? notes = null)
    {
        EnsureInProgress();
        FindSession(sessionId).Complete(performedAtUtc, painScore, notes);
    }

    public void MarkSessionMissed(Guid sessionId)
    {
        EnsureInProgress();
        FindSession(sessionId).MarkMissed();
    }

    /// <summary>
    /// Changes how many sessions the plan has, for example to finish early or to add sessions.
    /// It cannot drop below the sessions already done or booked.
    /// </summary>
    public void ChangePlannedSessionCount(int count)
    {
        EnsureEditable();
        var used = CountedSessions.Count();
        if (count < Math.Max(1, used))
        {
            throw new DomainException($"Seans sayısı yapılmış veya planlanmış {used} seanstan az olamaz.");
        }

        if (count > MaxSessionCount)
        {
            throw new DomainException($"Bir plan en fazla {MaxSessionCount} seans içerebilir.");
        }

        PlannedSessionCount = count;
    }

    /// <summary>A booked session the patient will not come to; its slot is freed for another date.</summary>
    public TreatmentSession ReleaseSession(Guid sessionId)
    {
        EnsureEditable();
        var session = FindSession(sessionId);
        if (session.Status != SessionStatus.Planned)
        {
            throw new InvalidStateTransitionException("Yalnızca planlanmış seans serbest bırakılabilir.");
        }

        return session;
    }

    public void CancelSession(Guid sessionId, string reason)
    {
        EnsureEditable();
        FindSession(sessionId).Cancel(RequireReason(reason));
    }

    protected override void EnsureCanComplete()
    {
        var counted = CountedSessions.ToList();
        var resolved = counted.Count(s => s.Status is SessionStatus.Completed or SessionStatus.Cancelled);

        if (counted.Any(s => s.Status == SessionStatus.Planned) || resolved < PlannedSessionCount)
        {
            throw new DomainException("Planı tamamlamak için tüm seanslar yapılmış veya gerekçeyle iptal edilmiş olmalıdır.");
        }

        if (CompletedSessionCount == 0)
        {
            throw new DomainException("Hiç seans yapılmamış bir plan tamamlanamaz, iptal edilmelidir.");
        }
    }

    private void EnsureInProgress()
    {
        if (!State.AllowsClinicalWork)
        {
            throw new InvalidStateTransitionException("Seans işlemi için tedavi planı devam ediyor olmalıdır.");
        }
    }

    private TreatmentSession FindSession(Guid sessionId) =>
        _sessions.FirstOrDefault(s => s.Id == sessionId && !s.IsDeleted)
        ?? throw new DomainException("Seans bu tedavi planında bulunamadı.");
}
