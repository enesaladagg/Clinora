using Clinora.Entities.Enums;
using Clinora.Entities.Exceptions;

namespace Clinora.Entities.Clinical.States;

/// <summary>
/// Rejects every operation the concrete state does not list. Concrete states only declare where
/// each allowed operation leads and what may be done to a record while it is in them.
/// </summary>
internal abstract class TreatmentStateBase : ITreatmentState
{
    public abstract TreatmentStatus Status { get; }

    public abstract string Caption { get; }

    public virtual bool IsClosed => false;

    public virtual bool AllowsClinicalWork => false;

    public virtual bool AllowsScheduling => !IsClosed;

    /// <summary>The operations this state allows and the status each one leads to.</summary>
    protected abstract IReadOnlyDictionary<TreatmentAction, TreatmentStatus> Transitions { get; }

    public bool Allows(TreatmentAction action) => Transitions.ContainsKey(action);

    public TreatmentStatus Start() => Next(TreatmentAction.Start, "başlatılamaz");

    public TreatmentStatus Suspend() => Next(TreatmentAction.Suspend, "askıya alınamaz");

    public TreatmentStatus Resume() => Next(TreatmentAction.Resume, "devam ettirilemez");

    public TreatmentStatus Complete() => Next(TreatmentAction.Complete, "tamamlanamaz");

    public TreatmentStatus Cancel() => Next(TreatmentAction.Cancel, "iptal edilemez");

    private TreatmentStatus Next(TreatmentAction action, string refusal)
        => Transitions.TryGetValue(action, out var next)
            ? next
            : throw new InvalidStateTransitionException($"\"{Caption}\" durumundaki kayıt {refusal}.");
}
