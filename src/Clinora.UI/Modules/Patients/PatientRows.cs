using Clinora.Entities.Enums;

namespace Clinora.UI.Modules.Patients;

// Editable grid rows. DevExpress date editors work with DateTime, the models with DateOnly.

internal sealed class AllergyRow
{
    public string? AllergenCode { get; set; }

    public AllergySeverity Severity { get; set; } = AllergySeverity.Moderate;

    public string? Reaction { get; set; }
}

internal sealed class ConditionRow
{
    public string? Icd10Code { get; set; }

    public string? Name { get; set; }

    public DateTime? DiagnosedOn { get; set; }
}

internal sealed class MedicationRow
{
    public Guid? Id { get; set; }

    public Guid? MedicationId { get; set; }

    public string? FreeTextName { get; set; }

    public string? Dosage { get; set; }

    public DateTime? StartDate { get; set; }

    public DateTime? EndDate { get; set; }
}
