using Clinora.Entities.Enums;

namespace Clinora.Entities.Clinical.States;

internal sealed class PlannedState : TreatmentStateBase
{
    public override TreatmentStatus Status => TreatmentStatus.Planned;

    public override string Caption => "Planlandı";

    protected override IReadOnlyDictionary<TreatmentAction, TreatmentStatus> Transitions { get; } =
        new Dictionary<TreatmentAction, TreatmentStatus>
        {
            [TreatmentAction.Start] = TreatmentStatus.InProgress,
            [TreatmentAction.Cancel] = TreatmentStatus.Cancelled,
        };
}

internal sealed class InProgressState : TreatmentStateBase
{
    public override TreatmentStatus Status => TreatmentStatus.InProgress;

    public override string Caption => "Devam ediyor";

    // Only a running record takes prescriptions and session results.
    public override bool AllowsClinicalWork => true;

    protected override IReadOnlyDictionary<TreatmentAction, TreatmentStatus> Transitions { get; } =
        new Dictionary<TreatmentAction, TreatmentStatus>
        {
            [TreatmentAction.Suspend] = TreatmentStatus.Suspended,
            [TreatmentAction.Complete] = TreatmentStatus.Completed,
            [TreatmentAction.Cancel] = TreatmentStatus.Cancelled,
        };
}

internal sealed class SuspendedState : TreatmentStateBase
{
    public override TreatmentStatus Status => TreatmentStatus.Suspended;

    public override string Caption => "Askıda";

    // A paused plan books nothing until it is resumed.
    public override bool AllowsScheduling => false;

    protected override IReadOnlyDictionary<TreatmentAction, TreatmentStatus> Transitions { get; } =
        new Dictionary<TreatmentAction, TreatmentStatus>
        {
            [TreatmentAction.Resume] = TreatmentStatus.InProgress,
            [TreatmentAction.Cancel] = TreatmentStatus.Cancelled,
        };
}

internal sealed class CompletedState : TreatmentStateBase
{
    public override TreatmentStatus Status => TreatmentStatus.Completed;

    public override string Caption => "Tamamlandı";

    public override bool IsClosed => true;

    protected override IReadOnlyDictionary<TreatmentAction, TreatmentStatus> Transitions { get; } =
        new Dictionary<TreatmentAction, TreatmentStatus>();
}

internal sealed class CancelledState : TreatmentStateBase
{
    public override TreatmentStatus Status => TreatmentStatus.Cancelled;

    public override string Caption => "İptal edildi";

    public override bool IsClosed => true;

    protected override IReadOnlyDictionary<TreatmentAction, TreatmentStatus> Transitions { get; } =
        new Dictionary<TreatmentAction, TreatmentStatus>();
}
