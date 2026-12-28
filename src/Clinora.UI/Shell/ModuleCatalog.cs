using Clinora.Business.Security;
using Clinora.UI.Modules.Ai;
using Clinora.UI.Modules.Dashboard;
using Clinora.UI.Modules.Organization;
using Clinora.UI.Modules.Patients;
using Clinora.UI.Modules.Scheduling;
using Clinora.UI.Modules.Settings;
using Clinora.UI.Modules.Treatments;

namespace Clinora.UI.Shell;

internal sealed record ModuleDescriptor(string Key, string Title, string Subtitle, string Group, Permission Permission, Type ControlType);

/// <summary>Every module of the application; the menu shows those the user is permitted to open.</summary>
internal static class ModuleCatalog
{
    public static IReadOnlyList<ModuleDescriptor> All { get; } =
    [
        new("dashboard", "Özet Paneli", "Randevular ve oranlar", "Klinik", Permission.ViewDashboard, typeof(DashboardModule)),
        new("today", "Bugün", "Hasta kabul ve günlük akış", "Klinik", Permission.ViewAppointments, typeof(TodayListControl)),
        new("patients", "Hastalar", "Hasta kayıtları ve geçmişleri", "Klinik", Permission.ViewPatients, typeof(PatientListControl)),
        new("calendar", "Randevu Takvimi", "Klinik randevuları", "Klinik", Permission.ViewAppointments, typeof(SchedulerModule)),
        new("treatments", "Muayene ve Tedavi", "Kayıtlar ve planlar", "Klinik", Permission.ViewClinical, typeof(TreatmentListControl)),
        new("laboratory", "Laboratuvar", "Tetkik istemleri ve sonuçları", "Klinik", Permission.ViewClinical, typeof(LabListControl)),
        new("imaging", "Röntgen ve MR", "Röntgen, MR, tomografi ve ultrason", "Klinik", Permission.ViewClinical, typeof(ImagingListControl)),
        new("aireports", "AI Rapor Geçmişi", "Analizler ve onaylar", "Klinik", Permission.ViewAiReports, typeof(AiReportListControl)),
        new("doctors", "Hekimler", "Kartlar ve giriş hesapları", "Yönetim", Permission.ManageOrganization, typeof(DoctorListControl)),
        new("departments", "Bölümler", "Poliklinikler ve süreler", "Yönetim", Permission.ManageOrganization, typeof(DepartmentListControl)),
        new("staff", "Personel", "Kartlar ve giriş hesapları", "Yönetim", Permission.ManageOrganization, typeof(StaffListControl)),
        new("audit", "İşlem Geçmişi", "Kim, ne zaman, ne yaptı", "Yönetim", Permission.ViewAuditLog, typeof(AuditLogControl)),
        new("settings", "Ayarlar", "Profil ve parola", "Hesap", Permission.ManageOwnAccount, typeof(SettingsModule)),
    ];
}
