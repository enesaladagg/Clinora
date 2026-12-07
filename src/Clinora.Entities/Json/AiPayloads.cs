using Clinora.Entities.Enums;

namespace Clinora.Entities.Json;

/// <summary>Structured anamnesis produced from a free-text clinical note.</summary>
public sealed class AnamnesisPayload
{
    public string ChiefComplaint { get; set; } = string.Empty;

    public List<string> ObjectiveFindings { get; set; } = [];

    public string PreliminaryAssessment { get; set; } = string.Empty;

    public List<RecommendedTestPayload> RecommendedTests { get; set; } = [];
}

public sealed class RecommendedTestPayload
{
    public string Name { get; set; } = string.Empty;

    public TestCategory Category { get; set; }

    public string Rationale { get; set; } = string.Empty;
}

/// <summary>Allergy and contraindication assessment.</summary>
public sealed class RiskPayload
{
    public string Summary { get; set; } = string.Empty;

    /// <summary>Null means no known risk was found; it does not mean "safe".</summary>
    public RiskSeverity? OverallSeverity { get; set; }

    public List<RiskFindingPayload> Findings { get; set; } = [];
}

public sealed class RiskFindingPayload
{
    public RiskSeverity Severity { get; set; }

    public RiskCategory Category { get; set; }

    public string Subject { get; set; } = string.Empty;

    public string ConflictsWith { get; set; } = string.Empty;

    public string Explanation { get; set; } = string.Empty;

    public string Recommendation { get; set; } = string.Empty;

    public FindingSource Source { get; set; }
}

/// <summary>Patient-friendly post-care instructions.</summary>
public sealed class PostCarePayload
{
    public string Summary { get; set; } = string.Empty;

    public List<string> Instructions { get; set; } = [];

    public List<string> WarningSigns { get; set; } = [];

    public List<FollowUpStepPayload> FollowUpTimeline { get; set; } = [];
}

public sealed class FollowUpStepPayload
{
    public int DayOffset { get; set; }

    public string Action { get; set; } = string.Empty;
}

public sealed class PatientSummaryPayload
{
    public string Overview { get; set; } = string.Empty;

    public List<string> Highlights { get; set; } = [];

    public List<string> FollowUps { get; set; } = [];
}
