using Clinora.Business.Security;
using Clinora.UI.Modules.Ai;
using Clinora.UI.Modules.Dashboard;
using Clinora.UI.Modules.Organization;
using Clinora.UI.Modules.Patients;
using Clinora.UI.Modules.Scheduling;
using Clinora.UI.Modules.Settings;
using Clinora.UI.Modules.Treatments;

namespace Clinora.UI.Shell;

internal sealed record ModuleDescriptor(string Key, string Title, string Group, Permission Permission, Type ControlType);

/// <summary>Every module of the application; the menu shows those the user is permitted to open.</summary>
internal static class ModuleCatalog
{
    public static IReadOnlyList<ModuleDescriptor> All { get; } =
    [
        new("dashboard", "Özet Paneli", "Klinik", Permission.ViewDashboard, typeof(DashboardModule)),
        new("today", "Bugün", "Klinik", Permission.ManageAppointments, typeof(TodayListControl)),
        new("patients", "Hastalar", "Klinik", Permission.ViewPatients, typeof(PatientListControl)),
        new("calendar", "Randevu Takvimi", "Klinik", Permission.ManageAppointments, typeof(SchedulerModule)),
        new("treatments", "Muayene ve Tedavi", "Klinik", Permission.ViewClinical, typeof(TreatmentListControl)),
        new("aireports", "AI Rapor Geçmişi", "Klinik", Permission.ViewAiReports, typeof(AiReportListControl)),
        new("doctors", "Hekimler", "Yönetim", Permission.ManageOrganization, typeof(DoctorListControl)),
        new("departments", "Bölümler", "Yönetim", Permission.ManageOrganization, typeof(DepartmentListControl)),
        new("staff", "Personel", "Yönetim", Permission.ManageOrganization, typeof(StaffListControl)),
        new("settings", "Ayarlar", "Hesap", Permission.ManageOwnAccount, typeof(SettingsModule)),
    ];
}
