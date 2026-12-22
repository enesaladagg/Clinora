using System.ComponentModel;
using DevExpress.Utils.Drawing;

namespace Clinora.UI.Shell;

/// <summary>Name of the open screen with one line about it.</summary>
[ToolboxItem(false)]
internal sealed class PageHeading : PaintedControl
{
    private string _title = string.Empty;
    private string _hint = string.Empty;

    [DefaultValue("")]
    public string Title { get => _title; set { Set(ref _title, value); AccessibleName = value; } }

    [DefaultValue("")]
    public string Hint { get => _hint; set => Set(ref _hint, value); }

    protected override Color Backdrop => ClinoraTheme.Surface;

    protected override void Draw(GraphicsCache cache)
    {
        var title = (int)Math.Ceiling(cache.CalcTextSize("Ğy", ClinoraTheme.PageTitle).Height);
        var hint = (int)Math.Ceiling(cache.CalcTextSize("Ğy", ClinoraTheme.Meta).Height);
        var top = (Height - title - hint) / 2;
        DrawText(cache, _title, ClinoraTheme.PageTitle, ClinoraTheme.Ink, new Rectangle(0, top, Width, title));
        DrawText(cache, _hint, ClinoraTheme.Meta, ClinoraTheme.Muted, new Rectangle(Px(2), top + title, Width, hint));
    }
}
