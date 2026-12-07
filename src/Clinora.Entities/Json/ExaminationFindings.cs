using Clinora.Entities.Enums;

namespace Clinora.Entities.Json;

/// <summary>Specialty-specific findings stored as a single jsonb document.</summary>
public sealed class ExaminationFindings
{
    public int SchemaVersion { get; set; } = 1;

    public ExaminationSpecialty Specialty { get; set; }

    public VitalSigns? Vitals { get; set; }

    public List<FindingItem> Items { get; set; } = [];

    public CardiologyFindings? Cardiology { get; set; }

    public DentalFindings? Dental { get; set; }

    public PhysiotherapyFindings? Physiotherapy { get; set; }
}

public sealed class VitalSigns
{
    public DateTime MeasuredAt { get; set; }

    public int? Systolic { get; set; }

    public int? Diastolic { get; set; }

    public int? Pulse { get; set; }

    public decimal? TemperatureC { get; set; }

    public int? OxygenSaturation { get; set; }

    public decimal? WeightKg { get; set; }

    public int? HeightCm { get; set; }
}

public sealed class FindingItem
{
    public string Code { get; set; } = string.Empty;

    public string Label { get; set; } = string.Empty;

    public string Value { get; set; } = string.Empty;

    public string? Unit { get; set; }

    public bool IsAbnormal { get; set; }
}

public sealed class CardiologyFindings
{
    public bool EcgPerformed { get; set; }

    public string? EcgRhythm { get; set; }

    public int? EjectionFraction { get; set; }

    public string? MurmurDescription { get; set; }
}

public sealed class DentalFindings
{
    public bool PanoramicXrayTaken { get; set; }

    public List<ToothRecord> Teeth { get; set; } = [];
}

public sealed class ToothRecord
{
    /// <summary>Tooth number in FDI two-digit notation.</summary>
    public int FdiNumber { get; set; }

    public string Condition { get; set; } = string.Empty;

    public string? PlannedProcedure { get; set; }
}

public sealed class PhysiotherapyFindings
{
    public int PainScore { get; set; }

    public List<RangeOfMotionMeasurement> RangeOfMotion { get; set; } = [];
}

public sealed class RangeOfMotionMeasurement
{
    public string Joint { get; set; } = string.Empty;

    public string Movement { get; set; } = string.Empty;

    public int Degrees { get; set; }
}
