namespace Clinora.UI.Modules.Treatments;

public sealed record TreatmentTarget(Guid TreatmentId, bool ShowLaboratory = false, bool ShowImaging = false);

public sealed record PlanTarget(Guid PlanId);

public sealed record SessionTarget(Guid PlanId, Guid SessionId);

public sealed record LabOrderTarget(Guid OrderId);

public sealed record ImagingTarget(Guid OrderId);

/// <summary>A picture to look at, saved or not.</summary>
public sealed record PictureTarget(string FileName, byte[] Content);
