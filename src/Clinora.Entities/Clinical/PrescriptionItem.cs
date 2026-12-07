using Clinora.Entities.Common;
using Clinora.Entities.Medical;

namespace Clinora.Entities.Clinical;

public sealed class PrescriptionItem : BaseEntity
{
    public Guid PrescriptionId { get; set; }

    public Prescription? Prescription { get; set; }

    public Guid MedicationId { get; set; }

    public Medication? Medication { get; set; }

    public string Dose { get; set; } = string.Empty;

    public string Frequency { get; set; } = string.Empty;

    public int DurationDays { get; set; }

    public string? Instructions { get; set; }
}
