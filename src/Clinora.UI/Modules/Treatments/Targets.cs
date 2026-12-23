namespace Clinora.UI.Modules.Treatments;

public sealed record TreatmentTarget(Guid TreatmentId, bool ShowLaboratory = false);

public sealed record PlanTarget(Guid PlanId);

public sealed record SessionTarget(Guid PlanId, Guid SessionId);

public sealed record LabOrderTarget(Guid OrderId);
