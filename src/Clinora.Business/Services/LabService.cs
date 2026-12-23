using Clinora.Business.Common;
using Clinora.Business.Dtos;
using Clinora.Business.Security;
using Clinora.DataAccess.UnitOfWork;
using Clinora.Entities.Clinical;
using Clinora.Entities.Enums;
using Clinora.Entities.Exceptions;
using FluentValidation;

namespace Clinora.Business.Services;

public interface ILabService
{
    /// <summary>
    /// Every laboratory value of the patient behind the record, newest first. Older visits are
    /// included, because a value says most when it is compared with the previous one.
    /// </summary>
    Task<IReadOnlyList<LabResultDto>> ListForPatientOfAsync(
        Guid treatmentId, CancellationToken cancellationToken = default);

    /// <summary>Laboratory lines of all patients, newest first; of one doctor when an id is given.</summary>
    Task<IReadOnlyList<LabListItem>> ListAsync(Guid? doctorId = null, CancellationToken cancellationToken = default);

    Task<LabOrderDto> GetOrderAsync(Guid orderId, CancellationToken cancellationToken = default);

    /// <summary>The report of one order for printing; refused while it has no value at all.</summary>
    Task<LabReportDto> GetReportAsync(Guid orderId, CancellationToken cancellationToken = default);

    Task<Guid> OrderAsync(LabOrderRequest request, CancellationToken cancellationToken = default);

    /// <summary>Enters or corrects values. Allowed after the visit is completed: reports arrive late.</summary>
    Task EnterResultsAsync(LabResultsModel model, CancellationToken cancellationToken = default);

    Task CancelOrderAsync(Guid orderId, CancellationToken cancellationToken = default);
}

internal sealed class LabService : ILabService
{
    private readonly IUnitOfWorkFactory _unitOfWork;
    private readonly IUserSessionContext _session;
    private readonly IValidator<LabOrderRequest> _orderValidator;
    private readonly IValidator<LabResultsModel> _resultsValidator;
    private readonly TimeProvider _timeProvider;

    public LabService(
        IUnitOfWorkFactory unitOfWork,
        IUserSessionContext session,
        IValidator<LabOrderRequest> orderValidator,
        IValidator<LabResultsModel> resultsValidator,
        TimeProvider timeProvider)
    {
        _unitOfWork = unitOfWork;
        _session = session;
        _orderValidator = orderValidator;
        _resultsValidator = resultsValidator;
        _timeProvider = timeProvider;
    }

    private DateTime Now => _timeProvider.GetUtcNow().UtcDateTime;

    public async Task<IReadOnlyList<LabResultDto>> ListForPatientOfAsync(
        Guid treatmentId, CancellationToken cancellationToken = default)
    {
        _session.Demand(Permission.ViewClinical);
        await using var work = await _unitOfWork.CreateAsync(cancellationToken);
        var record = await work.ClinicalRecords.RequireAsync(treatmentId, cancellationToken);
        var orders = await work.Repository<LabOrder>().ListWithAsync(
            o => o.Treatment!.PatientId == record.PatientId, cancellationToken, o => o.Results, o => o.Treatment!.Doctor);
        return orders.OrderByDescending(o => o.OrderedAt).SelectMany(Lines).ToList();
    }

    public async Task<IReadOnlyList<LabListItem>> ListAsync(
        Guid? doctorId = null, CancellationToken cancellationToken = default)
    {
        _session.Demand(Permission.ViewClinical);
        await using var work = await _unitOfWork.CreateAsync(cancellationToken);
        var orders = await work.Repository<LabOrder>().ListWithAsync(
            o => doctorId == null || o.Treatment!.DoctorId == doctorId, cancellationToken,
            o => o.Results, o => o.Treatment!.Doctor, o => o.Treatment!.Patient);
        return orders
            .OrderByDescending(o => o.OrderedAt)
            .SelectMany(o => Lines(o).Select(l => new LabListItem(
                o.TreatmentId, o.Treatment!.Patient!.FullName, o.Treatment.Patient.ProtocolNumber, l)))
            .ToList();
    }

    public async Task<LabOrderDto> GetOrderAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        _session.Demand(Permission.ViewClinical);
        await using var work = await _unitOfWork.CreateAsync(cancellationToken);
        var order = await FindAsync(work, orderId, cancellationToken);
        return Describe(order);
    }

    public async Task<LabReportDto> GetReportAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        _session.Demand(Permission.ViewClinical);
        await using var work = await _unitOfWork.CreateAsync(cancellationToken);
        var order = await work.Repository<LabOrder>().FindWithAsync(
            o => o.Id == orderId, cancellationToken,
            o => o.Results, o => o.Treatment!.Doctor, o => o.Treatment!.Patient, o => o.Treatment!.Department)
            ?? throw new EntityNotFoundException();
        if (order.ResultedAt is not { } resultedAt || order.Results.All(r => r.Value is null))
        {
            throw new DomainException("Sonucu girilmemiş tetkik için rapor oluşturulamaz.");
        }

        return new LabReportDto(
            TreatmentService.FactsOf(order.Treatment!), Describe(order), resultedAt, order.Results.All(r => r.Value is not null));
    }

    public async Task<Guid> OrderAsync(LabOrderRequest request, CancellationToken cancellationToken = default)
    {
        var session = _session.Demand(Permission.EditClinical);
        await _orderValidator.ValidateAndThrowAsync(request, cancellationToken);

        await using var work = await _unitOfWork.CreateAsync(cancellationToken);
        var record = await work.ClinicalRecords.FindWithAsync(
            r => r.Id == request.TreatmentId, cancellationToken, r => r.Patient)
            ?? throw new EntityNotFoundException();
        TreatmentService.EnsureOwner(session, record.DoctorId);

        var order = record.OrderLabTests(
            request.TestCodes.Select(LabTestCatalog.Find), record.Patient!.Gender, Now, PersonMapping.Blank(request.Notes));
        await work.CommitAsync(cancellationToken);
        return order.Id;
    }

    public async Task EnterResultsAsync(LabResultsModel model, CancellationToken cancellationToken = default)
    {
        await _resultsValidator.ValidateAndThrowAsync(model, cancellationToken);
        await ChangeAsync(model.OrderId, (work, order) =>
        {
            work.Repository<LabOrder>().SetExpectedVersion(order, model.Version);
            order.EnterResults(model.Values, Now);
        }, cancellationToken);
    }

    public Task CancelOrderAsync(Guid orderId, CancellationToken cancellationToken = default)
        => ChangeAsync(orderId, (_, order) => order.Cancel(), cancellationToken);

    private async Task ChangeAsync(
        Guid orderId, Action<IUnitOfWork, LabOrder> change, CancellationToken cancellationToken)
    {
        var session = _session.Demand(Permission.EditClinical);
        await using var work = await _unitOfWork.CreateAsync(cancellationToken);
        var order = await FindAsync(work, orderId, cancellationToken);
        TreatmentService.EnsureOwner(session, order.Treatment!.DoctorId);
        if (order.Treatment.Status == TreatmentStatus.Cancelled)
        {
            throw new InvalidStateTransitionException("İptal edilmiş bir kaydın tetkikleri değiştirilemez.");
        }

        change(work, order);
        await work.CommitAsync(cancellationToken);
    }

    private static async Task<LabOrder> FindAsync(
        IUnitOfWork work, Guid orderId, CancellationToken cancellationToken)
        => await work.Repository<LabOrder>().FindWithAsync(
            o => o.Id == orderId, cancellationToken, o => o.Results, o => o.Treatment!.Doctor)
            ?? throw new EntityNotFoundException();

    private LabOrderDto Describe(LabOrder order) => new(
        order.Id, order.TreatmentId, order.OrderedAt, order.Notes, Lines(order).ToList(), order.Version);

    /// <summary>The lines of an order in the fixed order of the catalogue.</summary>
    private IEnumerable<LabResultDto> Lines(LabOrder order)
    {
        var record = order.Treatment!;
        var mine = _session.Has(Permission.EditClinical) && _session.Current?.DoctorId == record.DoctorId
            && record.Status != TreatmentStatus.Cancelled && order.Status != LabOrderStatus.Cancelled;
        var untouched = order.Results.All(r => r.Value is null);
        // What a cancelled visit still waited for will not come any more.
        var status = record.Status == TreatmentStatus.Cancelled && order.Status == LabOrderStatus.Requested
            ? LabOrderStatus.Cancelled
            : order.Status;
        return LabTestCatalog.All
            .Join(order.Results, t => t.Code, r => r.TestCode, (_, r) => r)
            .Select(r => new LabResultDto(
                r.Id, order.Id, order.OrderedAt, status, r.TestCode, r.TestName, r.Unit, r.Value,
                r.ReferenceLow, r.ReferenceHigh, r.Flag, record.Doctor!.DisplayName, mine, mine && untouched));
    }
}
