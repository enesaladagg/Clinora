using System.Globalization;
using Clinora.Entities.Common;
using DevExpress.XtraEditors;

namespace Clinora.UI.Bootstrap;

/// <summary>Process wide look, culture and localization. Run before any window is created.</summary>
public static class UiSetup
{
    public static void Apply()
    {
        // Turkish, but dates always with two digit days (09.12.2026 rather than 9.12.2026).
        var culture = (CultureInfo)TurkishText.Culture.Clone();
        culture.DateTimeFormat.ShortDatePattern = "dd.MM.yyyy";
        // Calendars cut these to two letters: "Pzt" and "Paz" would leave Monday and Sunday almost alike.
        culture.DateTimeFormat.AbbreviatedDayNames = ["Pa", "Pt", "Sa", "Ça", "Pe", "Cu", "Ct"];
        culture.DateTimeFormat.ShortestDayNames = ["Pa", "Pt", "Sa", "Ça", "Pe", "Cu", "Ct"];
        CultureInfo.DefaultThreadCurrentCulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;
        Thread.CurrentThread.CurrentCulture = culture;
        Thread.CurrentThread.CurrentUICulture = culture;

        WindowsFormsSettings.SetPerMonitorDpiAware();
        ClinoraTheme.Initialize();
        DevExpress.XtraEditors.Controls.Localizer.Active = new TurkishEditorsLocalizer();
        DevExpress.XtraGrid.Localization.GridLocalizer.Active = new TurkishGridLocalizer();
        DevExpress.XtraBars.Localization.BarLocalizer.Active = new TurkishBarLocalizer();
        DevExpress.XtraBars.Docking2010.DocumentManagerLocalizer.Active = new TurkishDocumentLocalizer();
        DevExpress.XtraScheduler.Localization.SchedulerLocalizer.Active = new TurkishSchedulerLocalizer();
        DevExpress.XtraRichEdit.Localization.XtraRichEditLocalizer.Active = new TurkishRichEditLocalizer();
        DevExpress.Dialogs.Core.Localization.DialogsLocalizer.Active = new TurkishFileDialogLocalizer();
    }
}
