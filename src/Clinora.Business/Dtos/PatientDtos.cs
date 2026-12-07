using Clinora.Entities.Enums;

namespace Clinora.Business.Dtos;

public sealed record PatientListItem(
    Guid Id, string ProtocolNumber, string FullName, string NationalId, DateOnly BirthDate, int Age,
    Gender Gender, string? Phone);

public sealed class AllergyModel
{
    public string AllergenCode { get; set; } = string.Empty;

    public string AllergenName { get; set; } = string.Empty;

    public AllergySeverity Severity { get; set; }

    public string? Reaction { get; set; }
}

public sealed class ChronicConditionModel
{
    public string Icd10Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public DateOnly? DiagnosedOn { get; set; }
}

public sealed class CurrentMedicationModel
{
    /// <summary>Null for a new row.</summary>
    public Guid? Id { get; set; }

    public Guid? MedicationId { get; set; }

    public string? FreeTextName { get; set; }

    public string? Dosage { get; set; }

    public DateOnly? StartDate { get; set; }

    public DateOnly? EndDate { get; set; }
}

public sealed class PatientEditModel : PersonEditModel
{
    public string ProtocolNumber { get; set; } = string.Empty;

    public BloodType? BloodType { get; set; }

    public bool HasPacemaker { get; set; }

    public string? Address { get; set; }

    public string? EmergencyContactName { get; set; }

    public string? EmergencyContactPhone { get; set; }

    public List<AllergyModel> Allergies { get; set; } = [];

    public List<ChronicConditionModel> ChronicConditions { get; set; } = [];

    public List<CurrentMedicationModel> Medications { get; set; } = [];
}

public sealed record PatientAppointmentRow(
    Guid Id, DateTime StartAt, string DoctorName, AppointmentType Type, AppointmentStatus Status, string? Reason);

public sealed record PatientTreatmentRow(
    Guid Id, DateTime CreatedAt, string RecordType, string DoctorName, string DepartmentName,
    string? Diagnosis, TreatmentStatus Status, int Progress);

/// <summary>Detail rows of the patient grid. Treatments are empty without clinical permission.</summary>
public sealed record PatientHistory(
    IReadOnlyList<PatientAppointmentRow> Appointments, IReadOnlyList<PatientTreatmentRow> Treatments);

public sealed record MedicationDto(
    Guid Id, string TradeName, string ActiveIngredient, string AtcCode, DrugClass DrugClass, MedicationForm Form);
