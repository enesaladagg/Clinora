using Clinora.Entities.Common;
using Clinora.Entities.Enums;
using Clinora.Entities.People;

namespace Clinora.Entities.Medical;

public sealed class PatientAllergy : BaseEntity
{
    public Guid PatientId { get; set; }

    public Patient? Patient { get; set; }

    public string AllergenCode { get; set; } = string.Empty;

    public string AllergenName { get; set; } = string.Empty;

    public string? Reaction { get; set; }

    public AllergySeverity Severity { get; set; }
}
