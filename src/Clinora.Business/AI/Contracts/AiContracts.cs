using Clinora.Entities.Enums;

namespace Clinora.Business.AI.Contracts;

// Everything here may leave the machine: no names, identity numbers, phones or addresses.

public sealed record AllergyContext(string Code, string Name, string? Severity = null);

public sealed record ConditionContext(string Icd10Code, string Name);

public sealed record MedicationContext(string Name, string? ActiveIngredient, DrugClass? DrugClass);

public sealed record PatientContext(
    int Age,
    string Gender,
    IReadOnlyList<AllergyContext> Allergies,
    IReadOnlyList<ConditionContext> ChronicConditions,
    IReadOnlyList<MedicationContext> CurrentMedications,
    bool HasPacemaker);

public sealed record ProposedDrug(string TradeName, string ActiveIngredient, string AtcCode, DrugClass DrugClass);

public sealed record ClinicalNoteRequest(PatientContext Patient, string DepartmentName, string RawNote);

public sealed record RiskCheckRequest(
    PatientContext Patient, IReadOnlyList<ProposedDrug> Drugs, IReadOnlyList<string> Procedures);

public sealed record PostCareRequest(
    PatientContext Patient,
    string DepartmentName,
    string Diagnosis,
    IReadOnlyList<ProposedDrug> Medications,
    IReadOnlyList<string> Procedures);

/// <summary>One earlier record. Clinical notes and the doctor's name are deliberately left out.</summary>
public sealed record PastVisit(
    DateOnly Date,
    bool IsOpen,
    string DepartmentName,
    string RecordType,
    string Status,
    string Complaint,
    string Diagnosis,
    string? Progress,
    IReadOnlyList<string> Medications);

public sealed record PatientSummaryRequest(
    PatientContext Patient, string DepartmentName, string CurrentComplaint, IReadOnlyList<PastVisit> History);

public sealed record RecommendedTest(string Name, TestCategory Category, string Rationale);

public sealed record AnamnesisResult(
    string ChiefComplaint,
    IReadOnlyList<string> ObjectiveFindings,
    string PreliminaryAssessment,
    IReadOnlyList<RecommendedTest> RecommendedTests)
{
    /// <summary>False when the engine recognised nothing in the note; there is then nothing to transfer.</summary>
    public bool IsAssessed => ChiefComplaint != Offline.AnamnesisParser.Unassessed;
}

/// <summary>A risk as reported by a provider, before the source is attributed.</summary>
public sealed record ProviderRiskFinding(
    RiskSeverity Severity,
    RiskCategory Category,
    string Subject,
    string ConflictsWith,
    string Explanation,
    string Recommendation);

public sealed record ProviderRiskResult(string Summary, IReadOnlyList<ProviderRiskFinding> Findings);

public sealed record RiskFinding(
    RiskSeverity Severity,
    RiskCategory Category,
    string Subject,
    string ConflictsWith,
    string Explanation,
    string Recommendation,
    FindingSource Source);

/// <summary>A null severity means no known risk was found; it does not mean "safe".</summary>
public sealed record RiskAssessmentResult(
    RiskSeverity? OverallSeverity, IReadOnlyList<RiskFinding> Findings, string Summary)
{
    public bool RequiresAcknowledgement => OverallSeverity >= RiskSeverity.High;
}

public sealed record FollowUpStep(int DayOffset, string Action);

public sealed record PostCareResult(
    string Summary,
    IReadOnlyList<string> Instructions,
    IReadOnlyList<string> WarningSigns,
    IReadOnlyList<FollowUpStep> FollowUpTimeline);

/// <summary>What the doctor should know before the consultation starts.</summary>
public sealed record PatientSummaryResult(
    string Overview, IReadOnlyList<string> Highlights, IReadOnlyList<string> FollowUps);

public sealed record AiResponse<T>(
    T Result,
    AiProviderKind Provider,
    string ModelId,
    bool IsOfflineFallback,
    int LatencyMs,
    IReadOnlyList<string> FallbackTrail)
{
    /// <summary>Stored report, used to record the doctor's review.</summary>
    public Guid? ReportId { get; init; }

    /// <summary>
    /// Caption shown while working. The doctor talks to one assistant; which engine answered is kept
    /// in the report history and in the settings.
    /// </summary>
    public string ProviderUsed => Provider switch
    {
        AiProviderKind.Offline => "Offline Demo Motoru",
        _ => "Clinora Asistan",
    };
}

/// <summary>Combined view of the three analyses.</summary>
public sealed record ClinicalAiAnalysisDto(
    string StructuredChiefComplaint,
    string ObjectiveFindingsSummary,
    IReadOnlyList<string> PreliminaryAssessments,
    IReadOnlyList<string> RecommendedTests,
    RiskSeverity? RiskLevel,
    IReadOnlyList<string> ContraindicationAlerts,
    string PatientCareInstructions,
    string ProviderUsed,
    bool IsOfflineFallback);
