using System.ComponentModel;
using DevExpress.Utils.Drawing;

namespace Clinora.UI.Theme;

/// <summary>A standalone status pill with a small dot, e.g. "Sistem çevrimiçi".</summary>
[ToolboxItem(false)]
internal sealed class PillLabel : PaintedControl
{
    private Tone _tone = Tone.Neutral;
    private Color _backdrop = ClinoraTheme.Canvas;
    private string _caption = string.Empty;

    [DefaultValue("")]
    public string Caption
    {
        get => _caption;
        set
        {
            Set(ref _caption, value);
            AccessibleName = value;
        }
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Tone Tone { get => _tone; set => Set(ref _tone, value); }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color BehindColor { get => _backdrop; set => Set(ref _backdrop, value); }

    /// <summary>Aligns the pill to the right edge of the control instead of the left.</summary>
    [DefaultValue(false)]
    public bool AlignRight { get; set; }

    protected override Color Backdrop => _backdrop;

    protected override void Draw(GraphicsCache cache)
    {
        if (_caption.Length == 0)
        {
            return;
        }

        var dot = Px(7);
        var height = Math.Min(Px(24), Height);
        var text = (int)Math.Ceiling(cache.CalcTextSize(_caption, ClinoraTheme.MetaStrong).Width) + Px(4);
        var width = Math.Min(Px(10) + dot + Px(6) + text + Px(8), Width);
        var pill = new Rectangle(AlignRight ? Width - width : 0, (Height - height) / 2, width, height);
        BadgePainter.Fill(cache, pill, height / 2F, _tone.Back);
        BadgePainter.Fill(cache, new Rectangle(pill.X + Px(10), pill.Y + (height - dot) / 2, dot, dot), dot / 2F, _tone.Fore);
        DrawText(cache, _caption, ClinoraTheme.MetaStrong, _tone.Fore,
            new Rectangle(pill.X + Px(16) + dot, pill.Y, pill.Width - Px(18) - dot, height));
    }
}
