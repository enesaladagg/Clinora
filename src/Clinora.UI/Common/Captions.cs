using System.Globalization;
using Clinora.Entities.Common;
using Clinora.Entities.Enums;
using Clinora.Entities.Medical;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraEditors.Repository;

namespace Clinora.UI.Common;

/// <summary>A value with its Turkish caption, for lookups.</summary>
public sealed record Option(object Value, string Text);

/// <summary>Turkish texts of enum values and codes.</summary>
internal static class Captions
{
    public static IReadOnlyList<Option> Allergens { get; } =
    [
        new(AllergenCodes.Penicillin, "Penisilin"),
        new(AllergenCodes.Cephalosporin, "Sefalosporin"),
        new(AllergenCodes.Nsaid, "NSAİİ"),
        new(AllergenCodes.Sulfonamide, "Sülfonamid"),
        new(AllergenCodes.LocalAnesthetic, "Lokal anestezik"),
        new(AllergenCodes.IodineContrast, "İyotlu kontrast"),
        new(AllergenCodes.Latex, "Lateks"),
        new(AllergenCodes.Peanut, "Yer fıstığı"),
        new(AllergenCodes.Pollen, "Polen"),
    ];

    public static IReadOnlyList<Option> OptionsOf<TEnum>()
        where TEnum : struct, Enum
        => Enum.GetValues<TEnum>().Select(v => new Option(v, Of(v))).ToList();

    public static string Of(object value) => value switch
    {
        Gender.Female => "Kadın",
        Gender.Male => "Erkek",
        BloodType.APositive => "A Rh+",
        BloodType.ANegative => "A Rh-",
        BloodType.BPositive => "B Rh+",
        BloodType.BNegative => "B Rh-",
        BloodType.AbPositive => "AB Rh+",
        BloodType.AbNegative => "AB Rh-",
        BloodType.OPositive => "0 Rh+",
        BloodType.ONegative => "0 Rh-",
        StaffPosition.Manager => "Klinik Yöneticisi",
        StaffPosition.Receptionist => "Hasta Kabul",
        StaffPosition.Nurse => "Hemşire",
        StaffPosition.Technician => "Teknisyen",
        UserRole.Admin => "Yönetici",
        UserRole.Doctor => "Hekim",
        UserRole.Receptionist => "Hasta Kabul",
        AllergySeverity.Mild => "Hafif",
        AllergySeverity.Moderate => "Orta",
        AllergySeverity.Severe => "Ağır",
        AppointmentStatus.Scheduled => "Planlandı",
        AppointmentStatus.Confirmed => "Onaylandı",
        AppointmentStatus.CheckedIn => "Geldi",
        AppointmentStatus.Completed => "Tamamlandı",
        AppointmentStatus.Cancelled => "İptal",
        AppointmentStatus.NoShow => "Gelmedi",
        AppointmentType.Consultation => "Muayene",
        AppointmentType.FollowUp => "Kontrol",
        AppointmentType.TherapySession => "Tedavi seansı",
        TreatmentStatus status => Entities.Clinical.States.TreatmentStates.For(status).Caption,
        SessionStatus.Planned => "Planlandı",
        SessionStatus.Completed => "Yapıldı",
        SessionStatus.Missed => "Gelmedi",
        SessionStatus.Cancelled => "İptal",
        LabOrderStatus.Requested => "Bekliyor",
        LabOrderStatus.Completed => "Sonuçlandı",
        LabOrderStatus.Cancelled => "İptal",
        LabFlag.Low => "Düşük",
        LabFlag.Normal => "Normal",
        LabFlag.High => "Yüksek",
        ImagingModality.XRay => "Röntgen",
        ImagingModality.Ultrasound => "Ultrason",
        ImagingModality.Mri => "MR",
        ImagingModality.Ct => "BT (tomografi)",
        ImagingSide.None => "Belirtilmedi",
        ImagingSide.Right => "Sağ",
        ImagingSide.Left => "Sol",
        ImagingSide.Both => "İki taraf",
        ImagingStatus.Requested => "Bekliyor",
        ImagingStatus.Reported => "Raporlandı",
        ImagingStatus.Cancelled => "İptal",
        RiskSeverity.Low => "Düşük",
        RiskSeverity.Moderate => "Orta",
        RiskSeverity.High => "Yüksek",
        RiskSeverity.Critical => "Kritik",
        FindingSource.RuleEngine => "Güvenlik kuralı",
        FindingSource.Ai => "Yapay zekâ",
        AiAnalysisType.Anamnesis => "Anamnez",
        AiAnalysisType.RiskGuard => "Risk kontrolü",
        AiAnalysisType.PostCare => "Bakım talimatı",
        AiAnalysisType.Summary => "Hasta özeti",
        AiProviderKind.Offline => "Çevrimdışı",
        AuditAction.SignedIn => "Oturum açtı",
        AuditAction.SignInFailed => "Başarısız giriş",
        AuditAction.PasswordChanged => "Parola değiştirdi",
        AuditAction.Viewed => "Görüntüledi",
        AuditAction.Created => "Ekledi",
        AuditAction.Updated => "Değiştirdi",
        AuditAction.Deleted => "Sildi",
        DayOfWeek day => TurkishText.Culture.DateTimeFormat.GetDayName(day),
        _ => Convert.ToString(value, CultureInfo.CurrentCulture) ?? string.Empty,
    };

    /// <summary>Text of a grid cell: enum captions and UTC instants shown in clinic time.</summary>
    public static string? CellText(object? value) => value switch
    {
        Enum e => Of(e),
        TimeSpan time => time.ToString(@"hh\:mm", CultureInfo.InvariantCulture),
        DateTime utc => ClinicTime.ToLocal(DateTime.SpecifyKind(utc, DateTimeKind.Utc))
            .ToString("dd.MM.yyyy HH:mm", TurkishText.Culture),
        _ => null,
    };

    public static void Bind(LookUpEdit editor, IReadOnlyList<Option> options) => Bind(editor.Properties, options);

    public static void Bind(RepositoryItemLookUpEdit editor, IReadOnlyList<Option> options)
    {
        editor.DataSource = options;
        editor.ValueMember = nameof(Option.Value);
        editor.DisplayMember = nameof(Option.Text);
        editor.Columns.Clear();
        editor.Columns.Add(new LookUpColumnInfo(nameof(Option.Text), string.Empty));
        editor.ShowHeader = false;
        editor.ShowFooter = false;
    }
}
