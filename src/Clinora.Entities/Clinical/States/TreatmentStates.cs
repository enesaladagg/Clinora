using Clinora.Entities.Enums;

namespace Clinora.Entities.Clinical.States;

/// <summary>Maps a persisted status to its stateless behaviour object.</summary>
public static class TreatmentStates
{
    private static readonly Dictionary<TreatmentStatus, ITreatmentState> States = new ITreatmentState[]
    {
        new PlannedState(),
        new InProgressState(),
        new SuspendedState(),
        new CompletedState(),
        new CancelledState(),
    }.ToDictionary(state => state.Status);

    public static ITreatmentState For(TreatmentStatus status) => States[status];
}
