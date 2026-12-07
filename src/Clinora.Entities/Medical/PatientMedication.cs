using Clinora.Entities.Common;
using Clinora.Entities.People;

namespace Clinora.Entities.Medical;

/// <summary>A drug the patient is using, from the catalogue or entered as free text.</summary>
public sealed class PatientMedication : BaseEntity
{
    public Guid PatientId { get; set; }

    public Patient? Patient { get; set; }

    public Guid? MedicationId { get; set; }

    public Medication? Medication { get; set; }

    public string? FreeTextName { get; set; }

    public string? Dosage { get; set; }

    public DateOnly? StartDate { get; set; }

    public DateOnly? EndDate { get; set; }
}
