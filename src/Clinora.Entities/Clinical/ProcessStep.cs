namespace Clinora.Entities.Clinical;

public enum ProcessStepState
{
    Pending,
    Active,
    Completed,
    Skipped,
}

/// <summary>One step of a clinical process, rendered by the progress indicator.</summary>
public sealed record ProcessStep(string Title, string? Description, ProcessStepState State);
