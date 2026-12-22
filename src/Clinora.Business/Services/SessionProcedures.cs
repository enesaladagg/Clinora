using Clinora.Entities.Enums;

namespace Clinora.Business.Services;

/// <summary>
/// The procedures offered while a session is planned. Picking a known name instead of typing one keeps
/// the contraindication rules reliable, because they look for words in the name.
/// </summary>
public static class SessionProcedures
{
    private static readonly string[] Physiotherapy =
    [
        "Egzersiz tedavisi",
        "Manuel terapi",
        "Sıcak uygulama",
        "Soğuk uygulama",
        "Ultrason tedavisi",
        "TENS uygulaması",
        "TENS ve sıcak uygulama",
        "Elektrik stimülasyonu",
        "İnterferansiyel akım",
        "Kısa dalga diyatermi",
        "Manyetik alan tedavisi",
        "Traksiyon",
        "Denge ve yürüme eğitimi",
    ];

    private static readonly string[] Dental =
    [
        "Kanal açılması",
        "Kanal şekillendirme",
        "Kanal dolgusu",
        "Kompozit restorasyon",
        "Diş taşı temizliği",
        "Diş çekimi",
        "İmplant yerleştirme",
    ];

    /// <summary>A department without a list of its own is offered everything.</summary>
    public static IReadOnlyList<string> For(ExaminationSpecialty specialty) => specialty switch
    {
        ExaminationSpecialty.Physiotherapy => Physiotherapy,
        ExaminationSpecialty.Dental => Dental,
        _ => [.. Physiotherapy, .. Dental],
    };
}
