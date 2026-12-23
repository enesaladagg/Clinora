using Clinora.Entities.Clinical.States;
using Clinora.Entities.Common;
using Clinora.Entities.Enums;
using Clinora.Entities.Exceptions;
using Clinora.Entities.Json;
using Clinora.Entities.Organization;
using Clinora.Entities.People;
using Clinora.Entities.Scheduling;

namespace Clinora.Entities.Clinical;

/// <summary>
/// Base of every treatment record. The lifecycle is delegated to <see cref="ITreatmentState"/>.
/// </summary>
public abstract class ClinicalRecord : BaseEntity
{
    private readonly List<Prescription> _prescriptions = [];
    private readonly List<LabOrder> _labOrders = [];
    private readonly List<ImagingOrder> _imagingOrders = [];

    public Guid PatientId { get; set; }

    public Patient? Patient { get; set; }

    public Guid DoctorId { get; set; }

    public Doctor? Doctor { get; set; }

    /// <summary>Department at the time of the record; a doctor may move later.</summary>
    public Guid DepartmentId { get; set; }

    public Department? Department { get; set; }

    public Guid? AppointmentId { get; set; }

    public Appointment? Appointment { get; set; }

    public TreatmentStatus Status { get; private set; } = TreatmentStatus.Planned;

    public string? StatusReason { get; private set; }

    public DateTime? StartedAt { get; private set; }

    public DateTime? CompletedAt { get; private set; }

    public string? ChiefComplaint { get; set; }

    public string? ClinicalNotes { get; set; }

    public string? DiagnosisCode { get; set; }

    public string? DiagnosisName { get; set; }

    public string? EpicrisisRtf { get; set; }

    public ExaminationFindings? ExaminationFindings { get; set; }

    public IReadOnlyCollection<Prescription> Prescriptions => _prescriptions;

    public IReadOnlyCollection<LabOrder> LabOrders => _labOrders;

    public IReadOnlyCollection<ImagingOrder> ImagingOrders => _imagingOrders;

    /// <summary>The behaviour of the current lifecycle state.</summary>
    public ITreatmentState State => TreatmentStates.For(Status);

    public bool IsClosed => State.IsClosed;

    /// <summary>Whether an operation is possible now; suspension also depends on the kind of record.</summary>
    public bool CanPerform(TreatmentAction action)
        => State.Allows(action) && (action != TreatmentAction.Suspend || SupportsSuspension);

    /// <summary>Whether this kind of record may be paused and resumed.</summary>
    public virtual bool SupportsSuspension => false;

    /// <summary>Turkish caption of the record kind.</summary>
    public abstract string RecordTypeName { get; }

    public abstract int GetProgressPercentage();

    public abstract IReadOnlyList<ProcessStep> GetProcessSteps();

    /// <summary>Throws when the record does not yet satisfy its completion rules.</summary>
    protected abstract void EnsureCanComplete();

    public void Start(DateTime nowUtc)
    {
        Status = TreatmentStates.For(Status).Start();
        StartedAt = nowUtc;
    }

    public void Suspend(string reason)
    {
        if (!SupportsSuspension)
        {
            throw new InvalidStateTransitionException($"{RecordTypeName} askıya alınamaz.");
        }

        var next = TreatmentStates.For(Status).Suspend();
        StatusReason = RequireReason(reason);
        Status = next;
    }

    public void Resume()
    {
        Status = TreatmentStates.For(Status).Resume();
        StatusReason = null;
    }

    public void Complete(DateTime nowUtc)
    {
        var next = TreatmentStates.For(Status).Complete();
        EnsureCanComplete();
        Status = next;
        CompletedAt = nowUtc;
    }

    public void Cancel(string reason)
    {
        var next = TreatmentStates.For(Status).Cancel();
        StatusReason = RequireReason(reason);
        Status = next;
    }

    public Prescription IssuePrescription(DateTime nowUtc, string? notes = null)
    {
        if (!State.AllowsClinicalWork)
        {
            throw new InvalidStateTransitionException("Reçete yalnızca devam eden bir kayda yazılabilir.");
        }

        var prescription = new Prescription { TreatmentId = Id, IssuedAt = nowUtc, Notes = notes };
        _prescriptions.Add(prescription);
        return prescription;
    }

    /// <summary>Asks for laboratory tests; the reference limits depend on the gender of the patient.</summary>
    public LabOrder OrderLabTests(IEnumerable<LabTest> tests, Gender gender, DateTime nowUtc, string? notes = null)
    {
        if (!State.AllowsClinicalWork)
        {
            throw new InvalidStateTransitionException("Tetkik yalnızca devam eden bir kayıtta istenebilir.");
        }

        var order = new LabOrder { TreatmentId = Id, OrderedAt = nowUtc, Notes = notes };
        foreach (var test in tests)
        {
            order.AddTest(test, gender);
        }

        if (order.Results.Count == 0)
        {
            throw new DomainException("En az bir tetkik seçin.");
        }

        _labOrders.Add(order);
        return order;
    }

    /// <summary>Asks for an X-ray, ultrasound, MRI or CT; what is dangerous for the patient needs a reason.</summary>
    public ImagingOrder OrderImaging(ImagingRequest request, Patient patient, DateTime nowUtc)
    {
        if (!State.AllowsClinicalWork)
        {
            throw new InvalidStateTransitionException("Görüntüleme yalnızca devam eden bir kayıtta istenebilir.");
        }

        var order = ImagingOrder.Create(Id, request, patient, nowUtc);
        _imagingOrders.Add(order);
        return order;
    }

    public void EnsureEditable()
    {
        if (IsClosed)
        {
            throw new InvalidStateTransitionException("Tamamlanmış veya iptal edilmiş kayıt değiştirilemez.");
        }
    }

    protected static string RequireReason(string reason) =>
        string.IsNullOrWhiteSpace(reason)
            ? throw new DomainException("Gerekçe girilmesi zorunludur.")
            : reason.Trim();
}
