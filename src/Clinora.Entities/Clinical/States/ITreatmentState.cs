using Clinora.Entities.Enums;

namespace Clinora.Entities.Clinical.States;

/// <summary>
/// Behaviour of one lifecycle state: which operations it allows, where each leads, and what may be
/// done to a record in this state. Callers ask the state instead of comparing status values.
/// </summary>
public interface ITreatmentState
{
    TreatmentStatus Status { get; }

    /// <summary>Turkish name of the state, as shown to users.</summary>
    string Caption { get; }

    /// <summary>A closed record is never changed again.</summary>
    bool IsClosed { get; }

    /// <summary>Prescriptions and session results may be recorded.</summary>
    bool AllowsClinicalWork { get; }

    /// <summary>New sessions may be booked.</summary>
    bool AllowsScheduling { get; }

    bool Allows(TreatmentAction action);

    TreatmentStatus Start();

    TreatmentStatus Suspend();

    TreatmentStatus Resume();

    TreatmentStatus Complete();

    TreatmentStatus Cancel();
}
