using Clinora.Entities.Enums;
using Clinora.Entities.Exceptions;

namespace Clinora.Entities.Clinical.States;

/// <summary>Rejects every operation; concrete states override only what they allow.</summary>
internal abstract class TreatmentStateBase : ITreatmentState
{
    public abstract TreatmentStatus Status { get; }

    protected abstract string StatusName { get; }

    public virtual TreatmentStatus Start() => throw Reject("başlatılamaz");

    public virtual TreatmentStatus Suspend() => throw Reject("askıya alınamaz");

    public virtual TreatmentStatus Resume() => throw Reject("devam ettirilemez");

    public virtual TreatmentStatus Complete() => throw Reject("tamamlanamaz");

    public virtual TreatmentStatus Cancel() => throw Reject("iptal edilemez");

    private InvalidStateTransitionException Reject(string action) =>
        new($"\"{StatusName}\" durumundaki kayıt {action}.");
}
