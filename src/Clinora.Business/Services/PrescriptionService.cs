using Clinora.Business.AI;
using Clinora.Business.AI.Contracts;
using Clinora.Business.AI.Offline;
using Clinora.Business.Common;
using Clinora.Business.Dtos;
using Clinora.Business.Security;
using Clinora.DataAccess.UnitOfWork;
using Clinora.Entities.Clinical;
using Clinora.Entities.Exceptions;
using Clinora.Entities.Medical;
using FluentValidation;

namespace Clinora.Business.Services;

/// <summary>Raised when a risky prescription is issued without a written justification.</summary>
public sealed class RiskAcknowledgementRequiredException : DomainException
{
    public RiskAcknowledgementRequiredException()
    {
    }

    public RiskAcknowledgementRequiredException(string message)
        : base(message)
    {
    }

    public RiskAcknowledgementRequiredException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    public RiskAcknowledgementRequiredException(RiskAssessmentResult assessment)
        : base("Yüksek riskli reçete: devam etmek için gerekçe yazmalısınız.")
        => Assessment = assessment;

    public RiskAssessmentResult? Assessment { get; }
}

public interface IPrescriptionService
{
    /// <summary>Instant rule based check while the prescription is being written.</summary>
    Task<RiskAssessmentResult> CheckAsync(
        Guid treatmentId, IReadOnlyCollection<Guid> medicationIds, CancellationToken cancellationToken = default);

    /// <summary>Repeats the rule check and refuses an unacknowledged high or critical risk.</summary>
    Task<Guid> IssueAsync(PrescriptionRequest request, CancellationToken cancellationToken = default);
}

internal sealed class PrescriptionService : IPrescriptionService
{
    private readonly IUnitOfWorkFactory _unitOfWork;
    private readonly IUserSessionContext _session;
    private readonly IValidator<PrescriptionRequest> _validator;
    private readonly PatientContextFactory _contexts;
    private readonly TimeProvider _timeProvider;

    public PrescriptionService(
        IUnitOfWorkFactory unitOfWork,
        IUserSessionContext session,
        IValidator<PrescriptionRequest> validator,
        PatientContextFactory contexts,
        TimeProvider timeProvider)
    {
        _unitOfWork = unitOfWork;
        _session = session;
        _validator = validator;
        _contexts = contexts;
        _timeProvider = timeProvider;
    }

    public async Task<RiskAssessmentResult> CheckAsync(
        Guid treatmentId, IReadOnlyCollection<Guid> medicationIds, CancellationToken cancellationToken = default)
    {
        var session = _session.Demand(Permission.EditClinical);
        await using var work = await _unitOfWork.CreateAsync(cancellationToken);
        var record = await work.ClinicalRecords.RequireAsync(treatmentId, cancellationToken);
        TreatmentService.EnsureOwner(session, record.DoctorId);
        return await EvaluateAsync(work, record.PatientId, medicationIds, cancellationToken);
    }

    public async Task<Guid> IssueAsync(PrescriptionRequest request, CancellationToken cancellationToken = default)
    {
        var session = _session.Demand(Permission.EditClinical);
        await _validator.ValidateAndThrowAsync(request, cancellationToken);

        await using var work = await _unitOfWork.CreateAsync(cancellationToken);
        var record = await work.ClinicalRecords.GetWithDetailsAsync(request.TreatmentId, cancellationToken)
            ?? throw new EntityNotFoundException();
        TreatmentService.EnsureOwner(session, record.DoctorId);

        var assessment = await EvaluateAsync(
            work, record.PatientId, request.Items.Select(i => i.MedicationId).ToList(), cancellationToken);
        if (assessment.RequiresAcknowledgement && string.IsNullOrWhiteSpace(request.RiskAcknowledgementReason))
        {
            throw new RiskAcknowledgementRequiredException(assessment);
        }

        var prescription = record.IssuePrescription(
            _timeProvider.GetUtcNow().UtcDateTime, PersonMapping.Blank(request.Notes));
        foreach (var item in request.Items)
        {
            prescription.AddItem(
                item.MedicationId, item.Dose.Trim(), item.Frequency.Trim(), item.DurationDays,
                PersonMapping.Blank(item.Instructions));
        }

        if (assessment.RequiresAcknowledgement)
        {
            prescription.AcknowledgeRisk(session.UserId, request.RiskAcknowledgementReason!);
        }

        await work.CommitAsync(cancellationToken);
        return prescription.Id;
    }

    private async Task<RiskAssessmentResult> EvaluateAsync(
        IUnitOfWork work, Guid patientId, IReadOnlyCollection<Guid> medicationIds, CancellationToken cancellationToken)
    {
        var (_, context) = await _contexts.CreateAsync(work, patientId, cancellationToken);
        var medications = await work.Repository<Medication>()
            .ListAsync(m => medicationIds.Contains(m.Id), cancellationToken);
        if (medications.Count != medicationIds.Distinct().Count())
        {
            throw new EntityNotFoundException("Seçilen ilaçlardan biri katalogda bulunamadı.");
        }

        return RiskRuleEngine.Evaluate(new RiskCheckRequest(
            context, medications.Select(PatientContextFactory.ToProposed).ToList(), []));
    }
}
