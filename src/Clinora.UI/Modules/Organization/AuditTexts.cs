using Clinora.Entities.Enums;

namespace Clinora.UI.Modules.Organization;

/// <summary>Turkish names of the records and fields that the activity log stores by their code names.</summary>
internal static class AuditTexts
{
    private const string OtherFields = "diğer alanlar";

    // Bookkeeping columns say nothing about what the user did.
    private static readonly HashSet<string> Technical = ["UpdatedAt", "UpdatedBy", "CreatedAt", "CreatedBy", "Version", "SearchName"];

    private static readonly Dictionary<string, string> Subjects = new()
    {
        ["Patient"] = "Hasta",
        ["PatientAllergy"] = "Hasta alerjisi",
        ["PatientChronicCondition"] = "Kronik hastalık",
        ["PatientMedication"] = "Kullanılan ilaç",
        ["Doctor"] = "Hekim",
        ["DoctorWorkingHour"] = "Çalışma saati",
        ["ClinicStaff"] = "Personel",
        ["Department"] = "Bölüm",
        ["UserAccount"] = "Giriş hesabı",
        ["Medication"] = "İlaç",
        ["Appointment"] = "Randevu",
        ["ClinicalRecord"] = "Klinik kayıt",
        ["OutpatientConsultation"] = "Muayene",
        ["MultiSessionTherapyPlan"] = "Tedavi planı",
        ["TreatmentSession"] = "Tedavi seansı",
        ["Prescription"] = "Reçete",
        ["PrescriptionItem"] = "Reçete kalemi",
        ["LabOrder"] = "Tetkik istemi",
        ["LabResult"] = "Tetkik sonucu",
        ["ImagingOrder"] = "Görüntüleme istemi",
        ["ImagingImage"] = "Çekim görüntüsü",
        ["AiAnalysisReport"] = "Yapay zekâ raporu",
    };

    private static readonly Dictionary<string, string> Fields = new()
    {
        ["FirstName"] = "ad",
        ["LastName"] = "soyad",
        ["NationalId"] = "T.C. kimlik no",
        ["BirthDate"] = "doğum tarihi",
        ["Gender"] = "cinsiyet",
        ["Phone"] = "telefon",
        ["Email"] = "e-posta",
        ["Address"] = "adres",
        ["BloodType"] = "kan grubu",
        ["HasPacemaker"] = "kalp pili",
        ["EmergencyContactName"] = "acil durum kişisi",
        ["EmergencyContactPhone"] = "acil durum telefonu",
        ["Severity"] = "ağırlık",
        ["Dosage"] = "doz",
        ["Name"] = "ad",
        ["Title"] = "unvan",
        ["Position"] = "görev",
        ["DepartmentId"] = "bölüm",
        ["DoctorId"] = "hekim",
        ["PatientId"] = "hasta",
        ["StartAt"] = "başlangıç",
        ["EndAt"] = "bitiş",
        ["StartTime"] = "başlangıç saati",
        ["EndTime"] = "bitiş saati",
        ["Status"] = "durum",
        ["StatusReason"] = "durum gerekçesi",
        ["CancellationReason"] = "iptal gerekçesi",
        ["Reason"] = "başvuru nedeni",
        ["Notes"] = "not",
        ["ChiefComplaint"] = "şikâyet",
        ["ClinicalNotes"] = "klinik not",
        ["DiagnosisCode"] = "tanı kodu",
        ["DiagnosisName"] = "tanı",
        ["EpicrisisRtf"] = "epikriz",
        ["FollowUpDate"] = "kontrol tarihi",
        ["StartedAt"] = "başlama zamanı",
        ["CompletedAt"] = "bitiş zamanı",
        ["PlannedAt"] = "planlanan zaman",
        ["PerformedAt"] = "yapılma zamanı",
        ["ProcedureName"] = "işlem",
        ["PainScore"] = "ağrı skoru",
        ["PlannedSessionCount"] = "planlanan seans",
        ["TherapyGoal"] = "tedavi hedefi",
        ["Value"] = "sonuç",
        ["ResultedAt"] = "sonuç zamanı",
        ["ReportedAt"] = "rapor zamanı",
        ["PerformedOn"] = "çekim tarihi",
        ["Facility"] = "çekim yeri",
        ["ReportedBy"] = "raporu yazan",
        ["Technique"] = "teknik",
        ["Findings"] = "bulgular",
        ["Conclusion"] = "sonuç",
        ["ImageCount"] = "görüntü sayısı",
        ["Role"] = "rol",
        ["Username"] = "kullanıcı adı",
        ["PasswordHash"] = "parola",
        ["FailedLoginCount"] = "hatalı deneme sayısı",
        ["LockedUntil"] = "kilit süresi",
        ["ReviewedAt"] = "onay zamanı",
        ["ReviewedBy"] = "onaylayan",
        ["RiskAcknowledgedBy"] = "risk onayı",
        ["RiskAcknowledgementReason"] = "risk gerekçesi",
    };

    public static string Subject(string name) => Subjects.GetValueOrDefault(name, "Kayıt");

    public static string Detail(AuditAction action, string? detail)
    {
        if (action != AuditAction.Updated || detail is null)
        {
            return detail ?? string.Empty;
        }

        var names = detail.Split(", ", StringSplitOptions.RemoveEmptyEntries)
            .Where(f => !Technical.Contains(f))
            .Select(f => Fields.GetValueOrDefault(f, OtherFields))
            .Distinct()
            .OrderBy(f => f == OtherFields)
            .ToList();
        return names.Count == 0 ? string.Empty : $"Değişen: {string.Join(", ", names)}";
    }
}
