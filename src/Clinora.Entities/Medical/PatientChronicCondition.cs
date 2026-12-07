using Clinora.Entities.Common;
using Clinora.Entities.People;

namespace Clinora.Entities.Medical;

public sealed class PatientChronicCondition : BaseEntity
{
    public Guid PatientId { get; set; }

    public Patient? Patient { get; set; }

    public string Icd10Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public DateOnly? DiagnosedOn { get; set; }
}
