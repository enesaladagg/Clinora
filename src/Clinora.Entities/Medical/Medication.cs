using Clinora.Entities.Common;
using Clinora.Entities.Enums;

namespace Clinora.Entities.Medical;

/// <summary>Drug catalogue entry used by prescriptions and the risk rules.</summary>
public sealed class Medication : BaseEntity
{
    public string TradeName { get; set; } = string.Empty;

    public string ActiveIngredient { get; set; } = string.Empty;

    public string AtcCode { get; set; } = string.Empty;

    public DrugClass DrugClass { get; set; }

    public MedicationForm Form { get; set; }
}
