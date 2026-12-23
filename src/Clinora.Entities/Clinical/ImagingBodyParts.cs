using Clinora.Entities.Common;
using Clinora.Entities.Enums;

namespace Clinora.Entities.Clinical;

/// <summary>Regions usually examined with each method, and which of them exist on both sides of the body.</summary>
public static class ImagingBodyParts
{
    private static readonly HashSet<string> Paired = new(
        ["Omuz", "Dirsek", "El bileği", "El", "Kalça", "Diz", "Ayak bileği", "Ayak", "Meme"],
        StringComparer.Create(TurkishText.Culture, ignoreCase: true));

    /// <summary>Suggestions only: another region may be typed.</summary>
    public static IReadOnlyList<string> For(ImagingModality modality) => modality switch
    {
        ImagingModality.XRay =>
        [
            "Akciğer", "Boyun omurgası", "Bel omurgası", "Omuz", "Dirsek", "El bileği", "El", "Kalça", "Diz",
            "Ayak bileği", "Ayak", "Çene (panoramik)",
        ],
        ImagingModality.Ultrasound => ["Tüm karın", "Üst karın", "Tiroit", "Böbrek ve mesane", "Meme", "Omuz", "Diz"],
        ImagingModality.Mri => ["Beyin", "Boyun omurgası", "Bel omurgası", "Omuz", "Kalça", "Diz", "Ayak bileği"],
        _ => ["Beyin", "Göğüs", "Karın", "Bel omurgası", "Paranazal sinüsler"],
    };

    /// <summary>A knee without "right" or "left" may lead to a picture of the wrong one.</summary>
    public static bool NeedsSide(string bodyPart) => Paired.Contains(bodyPart.Trim());
}
