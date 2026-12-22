using System.ComponentModel;
using DevExpress.Utils.Drawing;

namespace Clinora.UI.Theme;

/// <summary>The white band above a dialog: what it is and, in one line, what it is for.</summary>
[ToolboxItem(false)]
internal sealed class DialogHeader : PaintedControl
{
    public const int LogicalHeight = 64;

    private string _title = string.Empty;
    private string _hint = string.Empty;

    [DefaultValue("")]
    public string Title { get => _title; set { Set(ref _title, value); AccessibleName = value; } }

    [DefaultValue("")]
    public string Hint { get => _hint; set => Set(ref _hint, value); }

    protected override Color Backdrop => ClinoraTheme.Surface;

    protected override void Draw(GraphicsCache cache)
    {
        var left = Px(22);
        var title = (int)Math.Ceiling(cache.CalcTextSize("Ğy", ClinoraTheme.DialogTitle).Height);
        var hint = _hint.Length == 0 ? 0 : (int)Math.Ceiling(cache.CalcTextSize("Ğy", ClinoraTheme.Body).Height);
        var top = (Height - title - hint) / 2;
        DrawText(cache, _title, ClinoraTheme.DialogTitle, ClinoraTheme.Ink, new Rectangle(left - Px(2), top, Width - left * 2, title));
        DrawText(cache, _hint, ClinoraTheme.Body, ClinoraTheme.Muted, new Rectangle(left, top + title, Width - left * 2, hint));
        cache.FillRectangle(ClinoraTheme.Border, new Rectangle(0, Height - 1, Width, 1));
    }
}

/// <summary>A message inside the dialog instead of a box in front of it.</summary>
[ToolboxItem(false)]
internal sealed class InlineBanner : PaintedControl
{
    private string _message = string.Empty;

    [DefaultValue("")]
    public string Message { get => _message; set { Set(ref _message, value); AccessibleName = value; } }

    /// <summary>The height the message needs at the given width.</summary>
    public int HeightFor(int width)
    {
        using var graphics = CreateGraphics();
        var text = graphics.MeasureString(_message, ClinoraTheme.Body, Math.Max(1, width - Px(82)));
        return (int)Math.Ceiling(text.Height) + Px(26);
    }

    protected override void Draw(GraphicsCache cache)
    {
        var box = new Rectangle(Px(16), Px(8), Width - Px(32), Height - Px(8));
        BadgePainter.Fill(cache, box, Px(8), Tone.Danger.Back);
        DrawIcon(cache, "warning", Tone.Danger.Fore, new Rectangle(box.X + Px(12), box.Y + (box.Height - Px(20)) / 2, Px(20), Px(20)));
        DrawText(cache, _message, ClinoraTheme.Body, Tone.Danger.Fore,
            new Rectangle(box.X + Px(42), box.Y, box.Width - Px(50), box.Height), wrap: true);
    }
}
