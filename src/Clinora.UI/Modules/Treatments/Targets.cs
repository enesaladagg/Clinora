namespace Clinora.UI.Modules.Treatments;

public sealed record TreatmentTarget(Guid TreatmentId);

public sealed record PlanTarget(Guid PlanId);

public sealed record SessionTarget(Guid PlanId, Guid SessionId);

public sealed record LabOrderTarget(Guid OrderId);
