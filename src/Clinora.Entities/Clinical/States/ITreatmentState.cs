using Clinora.Entities.Enums;

namespace Clinora.Entities.Clinical.States;

/// <summary>Behaviour of one lifecycle state. Each operation returns the next status.</summary>
public interface ITreatmentState
{
    TreatmentStatus Status { get; }

    TreatmentStatus Start();

    TreatmentStatus Suspend();

    TreatmentStatus Resume();

    TreatmentStatus Complete();

    TreatmentStatus Cancel();
}
