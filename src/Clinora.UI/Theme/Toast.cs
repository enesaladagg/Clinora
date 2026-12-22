using DevExpress.XtraBars.Alerter;

namespace Clinora.UI.Theme;

/// <summary>Short confirmations that slide in at the corner and leave on their own.</summary>
internal static class Toast
{
    public static void Success(Control? owner, string title, string text = "", Action? onClick = null)
        => Show(owner, title, text, "check", ClinoraTheme.Emerald, onClick);

    public static void Info(Control? owner, string title, string text = "")
        => Show(owner, title, text, "info", ClinoraTheme.Sky, null);

    public static void Warn(Control? owner, string title, string text = "")
        => Show(owner, title, text, "warning", ClinoraTheme.Amber, null);

    private static void Show(Control? owner, string title, string text, string icon, Color color, Action? onClick)
    {
        // A dialog that just closed hands the message to the window behind it.
        var form = owner?.FindForm() is { IsDisposed: false, Visible: true } visible
            ? visible
            : Application.OpenForms.Cast<Form>().LastOrDefault(f => f.Visible && f is Shell.MainForm);
        if (form is null)
        {
            return;
        }

        var alert = new AlertControl
        {
            AutoFormDelay = onClick is null ? 3500 : 8000,
            FormLocation = AlertFormLocation.BottomRight,
            FormShowingEffect = AlertFormShowingEffect.SlideHorizontal,
            ShowPinButton = false,
        };
        alert.AppearanceCaption.Font = ClinoraTheme.BodyStrong;
        alert.AppearanceCaption.ForeColor = ClinoraTheme.Ink;
        alert.AppearanceText.Font = ClinoraTheme.Body;
        alert.AppearanceText.ForeColor = ClinoraTheme.Muted;
        var info = new AlertInfo(title, text.Length == 0 ? " " : text);
        info.ImageOptions.SvgImage = Icons.Get(icon, color);
        info.ImageOptions.SvgImageSize = new Size(24, 24);
        if (onClick is not null)
        {
            alert.AlertClick += (_, _) => onClick();
        }

        // Released after its closing has finished; a window that is already gone takes the alert with it.
        alert.FormClosing += (_, _) =>
        {
            if (form is { IsHandleCreated: true, IsDisposed: false })
            {
                form.BeginInvoke(alert.Dispose);
            }
        };
        alert.Show(form, info);
    }
}
