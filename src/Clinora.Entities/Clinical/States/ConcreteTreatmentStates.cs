using Clinora.Entities.Enums;

namespace Clinora.Entities.Clinical.States;

internal sealed class PlannedState : TreatmentStateBase
{
    public override TreatmentStatus Status => TreatmentStatus.Planned;

    protected override string StatusName => "Planlandı";

    public override TreatmentStatus Start() => TreatmentStatus.InProgress;

    public override TreatmentStatus Cancel() => TreatmentStatus.Cancelled;
}

internal sealed class InProgressState : TreatmentStateBase
{
    public override TreatmentStatus Status => TreatmentStatus.InProgress;

    protected override string StatusName => "Devam ediyor";

    public override TreatmentStatus Suspend() => TreatmentStatus.Suspended;

    public override TreatmentStatus Complete() => TreatmentStatus.Completed;

    public override TreatmentStatus Cancel() => TreatmentStatus.Cancelled;
}

internal sealed class SuspendedState : TreatmentStateBase
{
    public override TreatmentStatus Status => TreatmentStatus.Suspended;

    protected override string StatusName => "Askıda";

    public override TreatmentStatus Resume() => TreatmentStatus.InProgress;

    public override TreatmentStatus Cancel() => TreatmentStatus.Cancelled;
}

internal sealed class CompletedState : TreatmentStateBase
{
    public override TreatmentStatus Status => TreatmentStatus.Completed;

    protected override string StatusName => "Tamamlandı";
}

internal sealed class CancelledState : TreatmentStateBase
{
    public override TreatmentStatus Status => TreatmentStatus.Cancelled;

    protected override string StatusName => "İptal edildi";
}
