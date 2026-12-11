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
        CultureInfo.DefaultThreadCurrentCulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;
        Thread.CurrentThread.CurrentCulture = culture;
        Thread.CurrentThread.CurrentUICulture = culture;

        WindowsFormsSettings.SetPerMonitorDpiAware();
        WindowsFormsSettings.DefaultLookAndFeel.SetSkinStyle("WXI");
        DevExpress.XtraEditors.Controls.Localizer.Active = new TurkishEditorsLocalizer();
        DevExpress.XtraGrid.Localization.GridLocalizer.Active = new TurkishGridLocalizer();
    }
}
