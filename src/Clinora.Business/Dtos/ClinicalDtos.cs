using Clinora.Entities.Clinical;
using Clinora.Entities.Enums;
using Clinora.Entities.Json;

namespace Clinora.Business.Dtos;

public sealed record AppointmentDto(
    Guid Id, Guid PatientId, string PatientName, Guid DoctorId, string DoctorName,
    DateTime StartAt, DateTime EndAt, AppointmentStatus Status, AppointmentType Type, string? Reason, uint Version);

public sealed class AppointmentEditModel
{
    public Guid? Id { get; set; }

    public Guid PatientId { get; set; }

    public Guid DoctorId { get; set; }

    /// <summary>UTC.</summary>
    public DateTime StartAt { get; set; }

    /// <summary>UTC.</summary>
    public DateTime EndAt { get; set; }

    public AppointmentType Type { get; set; }

    public string? Reason { get; set; }

    public uint Version { get; set; }
}

public sealed record TimeSlot(DateTime StartAt, DateTime EndAt);

public sealed record SessionDto(
    Guid Id, int SequenceNo, SessionStatus Status, DateTime PlannedAt, DateTime? PerformedAt,
    string ProcedureName, int? PainScore, string? Notes, string? RiskAcknowledgementReason);

public sealed record PrescriptionItemDto(
    Guid MedicationId, string MedicationName, string Dose, string Frequency, int DurationDays, string? Instructions);

public sealed record PrescriptionDto(
    Guid Id, string PrescriptionNumber, DateTime IssuedAt, string? Notes, string? RiskAcknowledgementReason,
    IReadOnlyList<PrescriptionItemDto> Items);

public sealed record TreatmentListItem(
    Guid Id, string RecordType, Guid PatientId, string PatientName, string DoctorName,
    TreatmentStatus Status, string? Diagnosis, DateTime CreatedAt, int Progress);

public sealed record AllergyInfo(string Name, AllergySeverity Severity);

/// <summary>What a doctor must see about the patient while writing the record.</summary>
public sealed record MedicalProfile(
    IReadOnlyList<AllergyInfo> Allergies,
    IReadOnlyList<string> ChronicConditions,
    IReadOnlyList<string> CurrentMedications,
    bool HasPacemaker)
{
    /// <summary>True when something here can make a prescription or procedure dangerous.</summary>
    public bool HasWarnings => HasPacemaker || Allergies.Count > 0 || ChronicConditions.Count > 0;
}

public sealed record TreatmentDetail(
    Guid Id,
    string RecordType,
    bool IsTherapyPlan,
    Guid PatientId,
    string PatientName,
    Guid DoctorId,
    string DoctorName,
    TreatmentStatus Status,
    string? StatusReason,
    string? ChiefComplaint,
    string? ClinicalNotes,
    string? DiagnosisCode,
    string? DiagnosisName,
    string? EpicrisisRtf,
    ExaminationFindings? Findings,
    ExaminationSpecialty Specialty,
    DateOnly? FollowUpDate,
    int? PlannedSessionCount,
    string? TherapyGoal,
    int Progress,
    IReadOnlyList<ProcessStep> Steps,
    IReadOnlyList<SessionDto> Sessions,
    IReadOnlyList<PrescriptionDto> Prescriptions,
    MedicalProfile Profile,
    uint Version,
    RecordAbilities Abilities,
    DocumentFacts Document);

/// <summary>What a printed document says about the patient and the doctor.</summary>
public sealed record DocumentFacts(
    string PatientName, string ProtocolNumber, string NationalId, DateOnly BirthDate, Gender Gender,
    string DoctorName, string DiplomaNumber, string DepartmentName, DateTime? StartedAt, DateTime? CompletedAt);

/// <summary>What the record's lifecycle state allows now; the screen enables its buttons from this.</summary>
public sealed record RecordAbilities(
    bool IsClosed,
    bool AllowsClinicalWork,
    bool AllowsScheduling,
    IReadOnlySet<TreatmentAction> Actions);

public sealed class ClinicalDataModel
{
    public Guid TreatmentId { get; set; }

    public string? ChiefComplaint { get; set; }

    public string? ClinicalNotes { get; set; }

    public string? DiagnosisCode { get; set; }

    public string? DiagnosisName { get; set; }

    public string? EpicrisisRtf { get; set; }

    public ExaminationFindings? Findings { get; set; }

    /// <summary>Consultations only.</summary>
    public DateOnly? FollowUpDate { get; set; }

    public uint Version { get; set; }
}

public sealed class TherapyPlanModel
{
    public Guid PatientId { get; set; }

    public int PlannedSessionCount { get; set; }

    public string TherapyGoal { get; set; } = string.Empty;

    public string? ChiefComplaint { get; set; }

    public string? DiagnosisCode { get; set; }

    public string? DiagnosisName { get; set; }
}

public sealed class SessionScheduleModel
{
    public Guid TreatmentId { get; set; }

    /// <summary>UTC.</summary>
    public DateTime StartAt { get; set; }

    public string ProcedureName { get; set; } = string.Empty;

    /// <summary>Required when the procedure carries a high risk for the patient.</summary>
    public string? RiskAcknowledgementReason { get; set; }
}

public sealed class PrescriptionItemModel
{
    public Guid MedicationId { get; set; }

    public string Dose { get; set; } = string.Empty;

    public string Frequency { get; set; } = string.Empty;

    public int DurationDays { get; set; } = 7;

    public string? Instructions { get; set; }
}

public sealed class PrescriptionRequest
{
    public Guid TreatmentId { get; set; }

    public string? Notes { get; set; }

    public List<PrescriptionItemModel> Items { get; set; } = [];

    /// <summary>Required when the rule engine reports a high or critical risk.</summary>
    public string? RiskAcknowledgementReason { get; set; }
}

/// <summary>One laboratory value of a patient, from any visit.</summary>
public sealed record LabResultDto(
    Guid Id, Guid OrderId, DateTime OrderedAt, LabOrderStatus OrderStatus, string TestCode, string TestName, string Unit,
    decimal? Value, decimal? ReferenceLow, decimal? ReferenceHigh, LabFlag? Flag, string DoctorName,
    bool CanEnter, bool CanCancel);

/// <summary>A laboratory line in the list of all patients.</summary>
public sealed record LabListItem(Guid TreatmentId, string PatientName, string ProtocolNumber, LabResultDto Line);

public sealed record LabOrderDto(
    Guid Id, Guid TreatmentId, DateTime OrderedAt, string? Notes, IReadOnlyList<LabResultDto> Results, uint Version);

/// <summary>What the printed report of one laboratory order says.</summary>
public sealed record LabReportDto(DocumentFacts Document, LabOrderDto Order, DateTime ResultedAt, bool IsComplete);

public sealed class LabOrderRequest
{
    public Guid TreatmentId { get; set; }

    public List<string> TestCodes { get; set; } = [];

    public string? Notes { get; set; }
}

public sealed class LabResultsModel
{
    public Guid OrderId { get; set; }

    /// <summary>Values by test code; a missing value stays empty.</summary>
    public Dictionary<string, decimal?> Values { get; set; } = [];

    public uint Version { get; set; }
}

public sealed record ImagingOrderDto(
    Guid Id, Guid TreatmentId, string PatientName, string ProtocolNumber, DateTime OrderedAt, ImagingModality Modality,
    string BodyPart, ImagingSide Side, string Question, ImagingStatus Status, string? Conclusion, int ImageCount,
    string DoctorName, bool CanReport);

public sealed record ImagingImageDto(Guid Id, string FileName, byte[] Content);

/// <summary>One examination with its report and pictures, as the window and the printed document need it.</summary>
public sealed record ImagingDetail(
    ImagingOrderDto Order, DocumentFacts Document, string? RiskReason, DateTime? ReportedAt, DateOnly? PerformedOn,
    string? Facility, string? ReportedBy, string? Technique, string? Findings,
    IReadOnlyList<ImagingImageDto> Images, uint Version);

public sealed class ImagingOrderRequest
{
    public Guid TreatmentId { get; set; }

    public ImagingModality Modality { get; set; }

    public string BodyPart { get; set; } = string.Empty;

    public ImagingSide Side { get; set; }

    public string Question { get; set; } = string.Empty;

    public bool? MayBePregnant { get; set; }

    public string? RiskReason { get; set; }
}

public sealed class ImagingReportModel
{
    public Guid OrderId { get; set; }

    public DateOnly? PerformedOn { get; set; }

    public string? Facility { get; set; }

    public string ReportedBy { get; set; } = string.Empty;

    public string? Technique { get; set; }

    public string Findings { get; set; } = string.Empty;

    public string Conclusion { get; set; } = string.Empty;

    public List<NewImage> NewImages { get; set; } = [];

    public List<Guid> RemovedImages { get; set; } = [];

    public uint Version { get; set; }
}

public sealed record NewImage(string FileName, byte[] Content);
