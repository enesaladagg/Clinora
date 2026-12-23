using Clinora.Business.Common;
using Clinora.Business.Dtos;
using Clinora.Business.Security;
using Clinora.DataAccess.UnitOfWork;
using Clinora.Entities.Clinical;
using Clinora.Entities.Enums;
using Clinora.Entities.Exceptions;
using FluentValidation;

namespace Clinora.Business.Services;

public interface IImagingService
{
    /// <summary>All examinations of the patient a record belongs to, newest first.</summary>
    Task<IReadOnlyList<ImagingOrderDto>> ListForPatientOfAsync(
        Guid treatmentId, CancellationToken cancellationToken = default);

    /// <summary>Examinations of all patients, newest first; of one doctor when an id is given.</summary>
    Task<IReadOnlyList<ImagingOrderDto>> ListAsync(Guid? doctorId = null, CancellationToken cancellationToken = default);

    /// <summary>One examination with its report and pictures.</summary>
    Task<ImagingDetail> GetAsync(Guid orderId, CancellationToken cancellationToken = default);

    Task<Guid> OrderAsync(ImagingOrderRequest request, CancellationToken cancellationToken = default);

    /// <summary>Writes or corrects the report. Allowed after the visit is completed: reports arrive late.</summary>
    Task ReportAsync(ImagingReportModel model, CancellationToken cancellationToken = default);

    Task CancelAsync(Guid orderId, CancellationToken cancellationToken = default);
}

internal sealed class ImagingService : IImagingService
{
    private readonly IUnitOfWorkFactory _unitOfWork;
    private readonly IUserSessionContext _session;
    private readonly IValidator<ImagingOrderRequest> _orderValidator;
    private readonly IValidator<ImagingReportModel> _reportValidator;
    private readonly TimeProvider _timeProvider;

    public ImagingService(
        IUnitOfWorkFactory unitOfWork,
        IUserSessionContext session,
        IValidator<ImagingOrderRequest> orderValidator,
        IValidator<ImagingReportModel> reportValidator,
        TimeProvider timeProvider)
    {
        _unitOfWork = unitOfWork;
        _session = session;
        _orderValidator = orderValidator;
        _reportValidator = reportValidator;
        _timeProvider = timeProvider;
    }

    private DateTime Now => _timeProvider.GetUtcNow().UtcDateTime;

    public async Task<IReadOnlyList<ImagingOrderDto>> ListForPatientOfAsync(
        Guid treatmentId, CancellationToken cancellationToken = default)
    {
        _session.Demand(Permission.ViewClinical);
        await using var work = await _unitOfWork.CreateAsync(cancellationToken);
        var record = await work.ClinicalRecords.RequireAsync(treatmentId, cancellationToken);
        var orders = await work.Repository<ImagingOrder>().ListWithAsync(
            o => o.Treatment!.PatientId == record.PatientId, cancellationToken,
            o => o.Treatment!.Doctor, o => o.Treatment!.Patient);
        return orders.OrderByDescending(o => o.OrderedAt).Select(Describe).ToList();
    }

    public async Task<IReadOnlyList<ImagingOrderDto>> ListAsync(
        Guid? doctorId = null, CancellationToken cancellationToken = default)
    {
        _session.Demand(Permission.ViewClinical);
        await using var work = await _unitOfWork.CreateAsync(cancellationToken);
        var orders = await work.Repository<ImagingOrder>().ListWithAsync(
            o => doctorId == null || o.Treatment!.DoctorId == doctorId, cancellationToken,
            o => o.Treatment!.Doctor, o => o.Treatment!.Patient);
        return orders.OrderByDescending(o => o.OrderedAt).Select(Describe).ToList();
    }

    public async Task<ImagingDetail> GetAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        _session.Demand(Permission.ViewClinical);
        await using var work = await _unitOfWork.CreateAsync(cancellationToken);
        var order = await FindAsync(work, orderId, cancellationToken);
        return new ImagingDetail(
            Describe(order), TreatmentService.FactsOf(order.Treatment!), order.RiskReason, order.ReportedAt,
            order.PerformedOn, order.Facility, order.ReportedBy, order.Technique, order.Findings,
            order.Images.OrderBy(i => i.Position)
                .Select(i => new ImagingImageDto(i.Id, i.FileName, i.Content)).ToList(),
            order.Version);
    }

    public async Task<Guid> OrderAsync(ImagingOrderRequest request, CancellationToken cancellationToken = default)
    {
        var session = _session.Demand(Permission.EditClinical);
        await _orderValidator.ValidateAndThrowAsync(request, cancellationToken);

        await using var work = await _unitOfWork.CreateAsync(cancellationToken);
        var record = await work.ClinicalRecords.FindWithAsync(
            r => r.Id == request.TreatmentId, cancellationToken, r => r.Patient)
            ?? throw new EntityNotFoundException();
        TreatmentService.EnsureOwner(session, record.DoctorId);

        var order = record.OrderImaging(
            new ImagingRequest(
                request.Modality, request.BodyPart, request.Side, request.Question, request.MayBePregnant,
                PersonMapping.Blank(request.RiskReason)),
            record.Patient!, Now);
        await work.CommitAsync(cancellationToken);
        return order.Id;
    }

    public async Task ReportAsync(ImagingReportModel model, CancellationToken cancellationToken = default)
    {
        await _reportValidator.ValidateAndThrowAsync(model, cancellationToken);
        await ChangeAsync(model.OrderId, (work, order) =>
        {
            work.Repository<ImagingOrder>().SetExpectedVersion(order, model.Version);
            foreach (var id in model.RemovedImages)
            {
                work.Repository<ImagingImage>().Remove(order.DetachImage(id));
            }

            foreach (var image in model.NewImages)
            {
                work.Repository<ImagingImage>().Add(order.AddImage(image.FileName, image.Content));
            }

            order.Report(
                new ImagingReport(
                    model.PerformedOn!.Value, PersonMapping.Blank(model.Facility), model.ReportedBy,
                    PersonMapping.Blank(model.Technique), model.Findings, model.Conclusion),
                Now);
        }, cancellationToken);
    }

    public Task CancelAsync(Guid orderId, CancellationToken cancellationToken = default)
        => ChangeAsync(orderId, (_, order) => order.Cancel(), cancellationToken);

    private async Task ChangeAsync(
        Guid orderId, Action<IUnitOfWork, ImagingOrder> change, CancellationToken cancellationToken)
    {
        var session = _session.Demand(Permission.EditClinical);
        await using var work = await _unitOfWork.CreateAsync(cancellationToken);
        var order = await FindAsync(work, orderId, cancellationToken);
        TreatmentService.EnsureOwner(session, order.Treatment!.DoctorId);
        if (order.Treatment.Status == TreatmentStatus.Cancelled)
        {
            throw new InvalidStateTransitionException("İptal edilmiş bir kaydın görüntülemeleri değiştirilemez.");
        }

        change(work, order);
        await work.CommitAsync(cancellationToken);
    }

    private static async Task<ImagingOrder> FindAsync(
        IUnitOfWork work, Guid orderId, CancellationToken cancellationToken)
        => await work.Repository<ImagingOrder>().FindWithAsync(
            o => o.Id == orderId, cancellationToken,
            o => o.Images, o => o.Treatment!.Doctor, o => o.Treatment!.Patient, o => o.Treatment!.Department)
            ?? throw new EntityNotFoundException();

    private ImagingOrderDto Describe(ImagingOrder order)
    {
        var record = order.Treatment!;
        // What a cancelled visit still waited for will not come any more.
        var status = record.Status == TreatmentStatus.Cancelled && order.Status == ImagingStatus.Requested
            ? ImagingStatus.Cancelled
            : order.Status;
        var mine = _session.Has(Permission.EditClinical) && _session.Current?.DoctorId == record.DoctorId
            && record.Status != TreatmentStatus.Cancelled && status != ImagingStatus.Cancelled;
        return new ImagingOrderDto(
            order.Id, order.TreatmentId, record.Patient!.FullName, record.Patient.ProtocolNumber, order.OrderedAt,
            order.Modality, order.BodyPart, order.Side, order.Question, status, order.Conclusion, order.ImageCount,
            record.Doctor!.DisplayName, mine);
    }
}
