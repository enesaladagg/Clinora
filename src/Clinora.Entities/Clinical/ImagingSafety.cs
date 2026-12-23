using Clinora.Entities.Enums;
using Clinora.Entities.People;

namespace Clinora.Entities.Clinical;

/// <summary>What makes an imaging method dangerous for a particular patient.</summary>
public static class ImagingSafety
{
    private const int YoungestMother = 12;
    private const int OldestMother = 55;

    /// <summary>X-rays and computed tomography expose the patient to ionising radiation.</summary>
    public static bool IsIonising(ImagingModality modality) => modality is ImagingModality.XRay or ImagingModality.Ct;

    /// <summary>Whether a possible pregnancy has to be asked about before the order is written.</summary>
    public static bool AsksForPregnancy(ImagingModality modality, Gender gender, DateOnly birthDate, DateOnly today)
    {
        var age = today.Year - birthDate.Year - (today < birthDate.AddYears(today.Year - birthDate.Year) ? 1 : 0);
        return IsIonising(modality) && gender == Gender.Female && age is >= YoungestMother and <= OldestMother;
    }

    /// <summary>Empty when nothing speaks against the method.</summary>
    public static IReadOnlyList<string> WarningsFor(ImagingModality modality, bool hasPacemaker, bool mayBePregnant)
    {
        var warnings = new List<string>();
        if (modality == ImagingModality.Mri && hasPacemaker)
        {
            warnings.Add("Hastada kalp pili var. Pilin MR ile uyumlu olduğu doğrulanmadan çekim yapılmamalıdır.");
        }

        if (IsIonising(modality) && mayBePregnant)
        {
            warnings.Add("Gebelik olasılığı var. Işın içermeyen ultrason veya MR düşünülmelidir.");
        }

        return warnings;
    }

    internal static bool AsksForPregnancy(ImagingModality modality, Patient patient, DateOnly today)
        => AsksForPregnancy(modality, patient.Gender, patient.BirthDate, today);
}
