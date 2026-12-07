using System.Globalization;
using Clinora.Entities.Common;
using DevExpress.XtraEditors;

namespace Clinora.UI.Bootstrap;

/// <summary>Process wide look, culture and localization. Run before any window is created.</summary>
public static class UiSetup
{
    public static void Apply()
    {
        var culture = TurkishText.Culture;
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
