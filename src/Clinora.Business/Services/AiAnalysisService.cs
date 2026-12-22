using System.Security.Cryptography;
using System.Text;
using Clinora.Business.AI;
using Clinora.Business.AI.Contracts;
using Clinora.Business.AI.Offline;
using Clinora.Business.AI.Pipeline;
using Clinora.Business.AI.Prompts;
using Clinora.Business.AI.Safety;
using Clinora.Business.Common;
using Clinora.Business.Security;
using Clinora.DataAccess.UnitOfWork;
using Clinora.Entities.Clinical;
using Clinora.Entities.Common;
using Clinora.Entities.Enums;
using Clinora.Entities.Exceptions;
using Clinora.Entities.Json;
using Clinora.Entities.Medical;
using Clinora.Entities.Organization;

namespace Clinora.Business.Services;

/// <summary>Decision support for the treating doctor. Results are advice, never applied automatically.</summary>
/// <summary>Null provider and date mean the text was composed locally, without AI.</summary>
public sealed record PatientPreview(PatientSummaryResult Summary, AiProviderKind? Provider, DateTime? CreatedAt);

public interface IAIAnalysisService
{
    /// <summary>The engine that would answer first, for the status badge.</summary>
    AiProviderKind PreferredProvider { get; }

    Task<AiResponse<AnamnesisResult>> ParseClinicalNoteAsync(
        Guid treatmentId, string rawNote, CancellationToken cancellationToken = default);

    /// <summary>
    /// The same for a note that is still being typed. Nothing is stored: a half sentence is not a report
    /// somebody has to approve. <see cref="KeepSuggestionAsync"/> stores it once the doctor opens it.
    /// </summary>
    Task<AiResponse<AnamnesisResult>> SuggestFromNoteAsync(
        Guid treatmentId, string rawNote, CancellationToken cancellationToken = default);

    Task<AiResponse<AnamnesisResult>> KeepSuggestionAsync(
        Guid treatmentId, string rawNote, AiResponse<AnamnesisResult> suggestion, CancellationToken cancellationToken = default);

    Task<AiResponse<RiskAssessmentResult>> AssessRiskAsync(
        Guid treatmentId,
        IReadOnlyCollection<Guid> medicationIds,
        IReadOnlyCollection<string> procedures,
        CancellationToken cancellationToken = default);

    Task<AiResponse<PostCareResult>> GeneratePostCareAsync(
        Guid treatmentId, CancellationToken cancellationToken = default);

    /// <summary>Summarizes the patient's earlier records before the consultation.</summary>
    Task<AiResponse<PatientSummaryResult>> SummarizePatientAsync(
        Guid treatmentId, CancellationToken cancellationToken = default);

    /// <summary>
    /// What can be shown when a record is opened: the last stored summary, or one composed on this
    /// computer. Calls no AI service and stores nothing.
    /// </summary>
    Task<PatientPreview> PreviewPatientAsync(Guid treatmentId, CancellationToken cancellationToken = default);

    /// <summary>Runs the three analyses and returns the combined view.</summary>
    Task<ClinicalAiAnalysisDto> AnalyzeAsync(
        Guid treatmentId,
        string rawNote,
        IReadOnlyCollection<Guid> medicationIds,
        IReadOnlyCollection<string> procedures,
        CancellationToken cancellationToken = default);
}

internal sealed class AiAnalysisService : IAIAnalysisService
{
    private const int MaxNoteLength = 4000;
    private const int MaxHistory = 10;

    private readonly IUnitOfWorkFactory _unitOfWork;
    private readonly IUserSessionContext _session;
    private readonly PatientContextFactory _contexts;
    private readonly AiFallbackChain _chain;

    public AiAnalysisService(
        IUnitOfWorkFactory unitOfWork,
        IUserSessionContext session,
        PatientContextFactory contexts,
        AiFallbackChain chain)
    {
        _unitOfWork = unitOfWork;
        _session = session;
        _contexts = contexts;
        _chain = chain;
    }

    public AiProviderKind PreferredProvider => _chain.PreferredProvider;

    public async Task<AiResponse<AnamnesisResult>> ParseClinicalNoteAsync(
        Guid treatmentId, string rawNote, CancellationToken cancellationToken = default)
    {
        var (subject, request) = await PrepareNoteAsync(treatmentId, rawNote, cancellationToken);
        var response = await AskAsync(request, cancellationToken);
        return await StoreNoteAsync(response, subject, request, cancellationToken);
    }

    public async Task<AiResponse<AnamnesisResult>> SuggestFromNoteAsync(
        Guid treatmentId, string rawNote, CancellationToken cancellationToken = default)
    {
        var (_, request) = await PrepareNoteAsync(treatmentId, rawNote, cancellationToken);
        return await AskAsync(request, cancellationToken);
    }

    public async Task<AiResponse<AnamnesisResult>> KeepSuggestionAsync(
        Guid treatmentId, string rawNote, AiResponse<AnamnesisResult> suggestion, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(suggestion);
        var (subject, request) = await PrepareNoteAsync(treatmentId, rawNote, cancellationToken);
        return await StoreNoteAsync(suggestion, subject, request, cancellationToken);
    }

    // No database session is held open while waiting for a provider.
    private Task<AiResponse<AnamnesisResult>> AskAsync(ClinicalNoteRequest request, CancellationToken cancellationToken)
        => _chain.ExecuteAsync((provider, token) => provider.ParseNoteAsync(request, token), cancellationToken);

    private async Task<(Subject Subject, ClinicalNoteRequest Request)> PrepareNoteAsync(
        Guid treatmentId, string rawNote, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(rawNote))
        {
            throw new DomainException("Ayrıştırılacak klinik notu yazın.");
        }

        if (rawNote.Length > MaxNoteLength)
        {
            throw new DomainException($"Klinik not en fazla {MaxNoteLength} karakter olabilir.");
        }

        var subject = await LoadAsync(treatmentId, cancellationToken);
        var request = new ClinicalNoteRequest(subject.Patient, subject.DepartmentName, subject.Mask(rawNote));

        return (subject, request);
    }

    private async Task<AiResponse<AnamnesisResult>> StoreNoteAsync(
        AiResponse<AnamnesisResult> response, Subject subject, ClinicalNoteRequest request, CancellationToken cancellationToken)
    {
        var result = response.Result;
        return await StoreAsync(response, subject, request, source => AiAnalysisReport.ForAnamnesis(
            source,
            new AnamnesisPayload
            {
                ChiefComplaint = result.ChiefComplaint,
                ObjectiveFindings = [.. result.ObjectiveFindings],
                PreliminaryAssessment = result.PreliminaryAssessment,
                RecommendedTests = result.RecommendedTests
                    .Select(t => new RecommendedTestPayload { Name = t.Name, Category = t.Category, Rationale = t.Rationale })
                    .ToList(),
            }), cancellationToken);
    }

    public async Task<AiResponse<RiskAssessmentResult>> AssessRiskAsync(
        Guid treatmentId,
        IReadOnlyCollection<Guid> medicationIds,
        IReadOnlyCollection<string> procedures,
        CancellationToken cancellationToken = default)
    {
        var subject = await LoadAsync(treatmentId, cancellationToken, medicationIds);
        var drugs = await LoadDrugsAsync(medicationIds, cancellationToken);
        var request = new RiskCheckRequest(subject.Patient, drugs, procedures.Select(subject.Mask).ToList());

        var rules = RiskRuleEngine.Evaluate(request);
        var response = await _chain.ExecuteAsync(
            (provider, token) => provider.AssessRiskAsync(request, token), cancellationToken);

        var merged = response.IsOfflineFallback ? rules : RiskMerger.Merge(rules, response.Result);
        var combined = new AiResponse<RiskAssessmentResult>(
            merged, response.Provider, response.ModelId, response.IsOfflineFallback,
            response.LatencyMs, response.FallbackTrail);

        return await StoreAsync(combined, subject, request, source => AiAnalysisReport.ForRisk(
            source,
            new RiskPayload
            {
                Summary = merged.Summary,
                OverallSeverity = merged.OverallSeverity,
                Findings = merged.Findings.Select(f => new RiskFindingPayload
                {
                    Severity = f.Severity,
                    Category = f.Category,
                    Subject = f.Subject,
                    ConflictsWith = f.ConflictsWith,
                    Explanation = f.Explanation,
                    Recommendation = f.Recommendation,
                    Source = f.Source,
                }).ToList(),
            }), cancellationToken);
    }

    public async Task<AiResponse<PostCareResult>> GeneratePostCareAsync(
        Guid treatmentId, CancellationToken cancellationToken = default)
    {
        var subject = await LoadAsync(treatmentId, cancellationToken);
        var request = new PostCareRequest(
            subject.Patient, subject.DepartmentName, subject.Diagnosis, subject.Prescribed, subject.Procedures);

        var response = await _chain.ExecuteAsync(
            (provider, token) => provider.GeneratePostCareAsync(request, token), cancellationToken);

        var result = response.Result;
        return await StoreAsync(response, subject, request, source => AiAnalysisReport.ForPostCare(
            source,
            new PostCarePayload
            {
                Summary = result.Summary,
                Instructions = [.. result.Instructions],
                WarningSigns = [.. result.WarningSigns],
                FollowUpTimeline = result.FollowUpTimeline
                    .Select(s => new FollowUpStepPayload { DayOffset = s.DayOffset, Action = s.Action })
                    .ToList(),
            }), cancellationToken);
    }

    public async Task<AiResponse<PatientSummaryResult>> SummarizePatientAsync(
        Guid treatmentId, CancellationToken cancellationToken = default)
    {
        var subject = await LoadAsync(treatmentId, cancellationToken);
        var request = new PatientSummaryRequest(
            subject.Patient,
            subject.DepartmentName,
            subject.Complaint,
            await LoadHistoryAsync(subject, cancellationToken));

        var response = await _chain.ExecuteAsync(
            (provider, token) => provider.SummarizeAsync(request, token), cancellationToken);

        var result = response.Result;
        return await StoreAsync(response, subject, request, source => AiAnalysisReport.ForSummary(
            source,
            new PatientSummaryPayload
            {
                Overview = result.Overview,
                Highlights = [.. result.Highlights],
                FollowUps = [.. result.FollowUps],
            }), cancellationToken);
    }

    public async Task<PatientPreview> PreviewPatientAsync(
        Guid treatmentId, CancellationToken cancellationToken = default)
    {
        var subject = await LoadAsync(treatmentId, cancellationToken);
        await using (var work = await _unitOfWork.CreateAsync(cancellationToken))
        {
            // Only a summary made for this visit is shown; an old one could describe another situation.
            var stored = (await work.Repository<AiAnalysisReport>().ListAsync(
                    r => r.TreatmentId == subject.TreatmentId && r.AnalysisType == AiAnalysisType.Summary,
                    cancellationToken))
                .OrderByDescending(r => r.CreatedAt)
                .FirstOrDefault();
            if (stored?.SummaryPayload is { } payload)
            {
                return new PatientPreview(
                    new PatientSummaryResult(payload.Overview, payload.Highlights, payload.FollowUps),
                    stored.Provider,
                    stored.CreatedAt);
            }
        }

        var request = new PatientSummaryRequest(
            subject.Patient,
            subject.DepartmentName,
            subject.Complaint,
            await LoadHistoryAsync(subject, cancellationToken));
        return new PatientPreview(SummaryComposer.Compose(request), null, null);
    }

    public async Task<ClinicalAiAnalysisDto> AnalyzeAsync(
        Guid treatmentId,
        string rawNote,
        IReadOnlyCollection<Guid> medicationIds,
        IReadOnlyCollection<string> procedures,
        CancellationToken cancellationToken = default)
    {
        var anamnesis = await ParseClinicalNoteAsync(treatmentId, rawNote, cancellationToken);
        var risk = await AssessRiskAsync(treatmentId, medicationIds, procedures, cancellationToken);
        var care = await GeneratePostCareAsync(treatmentId, cancellationToken);

        // The badge reports the weakest tier that took part.
        var weakest = new[]
        {
            (anamnesis.Provider, anamnesis.ProviderUsed),
            (risk.Provider, risk.ProviderUsed),
            (care.Provider, care.ProviderUsed),
        }.MaxBy(p => p.Provider);

        return new ClinicalAiAnalysisDto(
            anamnesis.Result.ChiefComplaint,
            string.Join("; ", anamnesis.Result.ObjectiveFindings),
            [anamnesis.Result.PreliminaryAssessment],
            anamnesis.Result.RecommendedTests.Select(t => t.Name).ToList(),
            risk.Result.OverallSeverity,
            risk.Result.Findings.Select(f => $"{f.Subject} / {f.ConflictsWith}: {f.Explanation}").ToList(),
            string.Join(Environment.NewLine, care.Result.Instructions),
            weakest.ProviderUsed,
            weakest.Provider == AiProviderKind.Offline);
    }

    private async Task<Subject> LoadAsync(
        Guid treatmentId, CancellationToken cancellationToken, IReadOnlyCollection<Guid>? underReview = null)
    {
        var session = _session.Demand(Permission.UseAi);
        await using var work = await _unitOfWork.CreateAsync(cancellationToken);
        var record = await work.ClinicalRecords.GetWithDetailsAsync(treatmentId, cancellationToken)
            ?? throw new EntityNotFoundException();
        TreatmentService.EnsureOwner(session, record.DoctorId);

        var department = await work.Repository<Department>().RequireAsync(record.DepartmentId, cancellationToken);
        var (patient, context) = await _contexts.CreateAsync(
            work, record.PatientId, cancellationToken, underReview is null ? null : (record.Id, underReview));
        string Mask(string text) => PatientDataMinimizer.Mask(text, patient.FirstName, patient.LastName);

        var prescribed = record.Prescriptions
            .SelectMany(p => p.Items)
            .Select(i => PatientContextFactory.ToProposed(i.Medication!))
            .Distinct()
            .ToList();
        var procedures = (record as MultiSessionTherapyPlan)?.Sessions
            .Select(s => Mask(s.ProcedureName))
            .Distinct()
            .ToList() ?? [];

        return new Subject(
            record.PatientId, record.Id, context, department.Name, Mask(record.DiagnosisName ?? string.Empty),
            prescribed, procedures, Mask(record.ChiefComplaint ?? string.Empty), Mask);
    }

    /// <summary>The most recent earlier records; cancelled ones did not take place.</summary>
    private async Task<IReadOnlyList<PastVisit>> LoadHistoryAsync(
        Subject subject, CancellationToken cancellationToken)
    {
        await using var work = await _unitOfWork.CreateAsync(cancellationToken);
        var records = await work.ClinicalRecords.ListByPatientAsync(subject.PatientId, cancellationToken);
        var prescribed = await work.Repository<PrescriptionItem>().ListWithAsync(
            i => i.Prescription!.Treatment!.PatientId == subject.PatientId,
            cancellationToken,
            i => i.Prescription,
            i => i.Medication);
        var medications = prescribed.ToLookup(i => i.Prescription!.TreatmentId, i => i.Medication!.TradeName);

        return records
            .Where(r => r.Id != subject.TreatmentId && r.Status != TreatmentStatus.Cancelled)
            .Take(MaxHistory)
            .Select(r => new PastVisit(
                DateOnly.FromDateTime(ClinicTime.ToLocal(r.StartedAt ?? r.CreatedAt)),
                r.Status is TreatmentStatus.InProgress or TreatmentStatus.Suspended,
                r.Department!.Name,
                r.RecordTypeName,
                Describe(r.Status),
                subject.Mask(r.ChiefComplaint ?? string.Empty),
                subject.Mask(r.DiagnosisName ?? string.Empty),
                Progress(r as MultiSessionTherapyPlan),
                medications[r.Id].Distinct().ToList()))
            .ToList();
    }

    private static string Describe(TreatmentStatus status) => Entities.Clinical.States.TreatmentStates.For(status).Caption;

    private static string? Progress(MultiSessionTherapyPlan? plan)
    {
        if (plan is null)
        {
            return null;
        }

        var done = plan.Sessions.Where(s => s.Status == SessionStatus.Completed).OrderBy(s => s.SequenceNo).ToList();
        var missed = plan.Sessions.Count(s => s.Status == SessionStatus.Missed);
        var text = $"{done.Count}/{plan.Sessions.Count} seans yapıldı";
        if (missed > 0)
        {
            text += $", {missed} seansa gelinmedi";
        }

        var scores = done.Where(s => s.PainScore is not null).Select(s => s.PainScore!.Value).ToList();
        return scores.Count == 0 ? text : $"{text}, ağrı skoru {scores[0]} → {scores[^1]}";
    }

    private async Task<IReadOnlyList<ProposedDrug>> LoadDrugsAsync(
        IReadOnlyCollection<Guid> medicationIds, CancellationToken cancellationToken)
    {
        await using var work = await _unitOfWork.CreateAsync(cancellationToken);
        var medications = await work.Repository<Medication>()
            .ListAsync(m => medicationIds.Contains(m.Id), cancellationToken);
        return medications.Select(PatientContextFactory.ToProposed).ToList();
    }

    private async Task<AiResponse<T>> StoreAsync<T, TRequest>(
        AiResponse<T> response,
        Subject subject,
        TRequest request,
        Func<AiReportSource, AiAnalysisReport> create,
        CancellationToken cancellationToken)
    {
        var trail = string.Join("; ", response.FallbackTrail);
        var report = create(new AiReportSource(
            subject.PatientId,
            subject.TreatmentId,
            response.Provider,
            response.ModelId,
            response.LatencyMs,
            Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(AiTask.WrapData(request)))),
            trail.Length == 0 ? null : trail[..Math.Min(trail.Length, 500)]));

        await using var work = await _unitOfWork.CreateAsync(cancellationToken);
        // Asking again with the same input does not add a second report waiting for approval.
        var repeated = (await work.Repository<AiAnalysisReport>().ListAsync(
                r => r.TreatmentId == report.TreatmentId && r.AnalysisType == report.AnalysisType
                    && r.InputHash == report.InputHash && r.Provider == report.Provider,
                cancellationToken))
            .OrderByDescending(r => r.CreatedAt)
            .FirstOrDefault();
        if (repeated is not null)
        {
            return response with { ReportId = repeated.Id };
        }

        work.Repository<AiAnalysisReport>().Add(report);
        await work.CommitAsync(cancellationToken);
        return response with { ReportId = report.Id };
    }

    private sealed record Subject(
        Guid PatientId,
        Guid TreatmentId,
        PatientContext Patient,
        string DepartmentName,
        string Diagnosis,
        IReadOnlyList<ProposedDrug> Prescribed,
        IReadOnlyList<string> Procedures,
        string Complaint,
        Func<string, string> Mask);
}
