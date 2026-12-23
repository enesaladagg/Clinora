using Clinora.Entities.Enums;
using Clinora.Entities.Exceptions;

namespace Clinora.Entities.Clinical;

/// <summary>Normal limits of a test; a missing limit means that side is never abnormal.</summary>
public sealed record LabRange(decimal? Low, decimal? High);

/// <summary>A laboratory test the clinic can order, with adult reference limits.</summary>
public sealed record LabTest(string Code, string Panel, string Name, string Unit, LabRange Female, LabRange Male)
{
    public LabRange RangeFor(Gender gender) => gender == Gender.Female ? Female : Male;
}

/// <summary>
/// The tests that can be ordered. A fixed list keeps names and units equal between visits, so that
/// the results of one test can be compared over time.
/// </summary>
public static class LabTestCatalog
{
    private const string BloodCount = "Hemogram";
    private const string Chemistry = "Biyokimya";
    private const string Lipids = "Lipid Profili";
    private const string Inflammation = "İltihap Göstergeleri";
    private const string Hormones = "Hormon ve Vitamin";

    public const string Hemoglobin = "HGB";
    public const string MeanCellVolume = "MCV";
    public const string Glucose = "GLU";
    public const string Creatinine = "KRE";
    public const string Potassium = "K";
    public const string Ldl = "LDL";
    public const string Crp = "CRP";
    public const string Sedimentation = "ESH";
    public const string Tsh = "TSH";
    public const string Ferritin = "FER";

    public static IReadOnlyList<LabTest> All { get; } =
    [
        Same(Hemoglobin, BloodCount, "Hemoglobin", "g/dL", 12m, 16m) with { Male = new LabRange(13.5m, 17.5m) },
        Same("WBC", BloodCount, "Lökosit", "10³/µL", 4m, 10m),
        Same("PLT", BloodCount, "Trombosit", "10³/µL", 150m, 400m),
        Same(MeanCellVolume, BloodCount, "MCV", "fL", 80m, 100m),
        Same(Glucose, Chemistry, "Açlık glukozu", "mg/dL", 70m, 100m),
        Same("A1C", Chemistry, "HbA1c", "%", 4m, 5.7m),
        Same(Creatinine, Chemistry, "Kreatinin", "mg/dL", 0.5m, 0.9m) with { Male = new LabRange(0.7m, 1.2m) },
        Same(Potassium, Chemistry, "Potasyum", "mmol/L", 3.5m, 5.1m),
        Same("NA", Chemistry, "Sodyum", "mmol/L", 136m, 145m),
        Same("ALT", Chemistry, "ALT", "U/L", null, 33m) with { Male = new LabRange(null, 41m) },
        Same("KOL", Lipids, "Total kolesterol", "mg/dL", null, 200m),
        Same(Ldl, Lipids, "LDL kolesterol", "mg/dL", null, 130m),
        Same("HDL", Lipids, "HDL kolesterol", "mg/dL", 50m, null) with { Male = new LabRange(40m, null) },
        Same("TG", Lipids, "Trigliserit", "mg/dL", null, 150m),
        Same(Crp, Inflammation, "CRP", "mg/L", null, 5m),
        Same(Sedimentation, Inflammation, "Sedimantasyon", "mm/saat", null, 20m) with { Male = new LabRange(null, 15m) },
        Same(Tsh, Hormones, "TSH", "mIU/L", 0.27m, 4.2m),
        Same(Ferritin, Hormones, "Ferritin", "ng/mL", 13m, 150m) with { Male = new LabRange(30m, 400m) },
        Same("B12", Hormones, "B12 vitamini", "pg/mL", 200m, 900m),
        Same("DVIT", Hormones, "D vitamini", "ng/mL", 30m, 100m),
    ];

    public static LabTest Find(string code)
        => All.FirstOrDefault(t => t.Code == code)
            ?? throw new DomainException($"'{code}' kodlu tetkik listede yok.");

    private static LabTest Same(string code, string panel, string name, string unit, decimal? low, decimal? high)
        => new(code, panel, name, unit, new LabRange(low, high), new LabRange(low, high));
}
