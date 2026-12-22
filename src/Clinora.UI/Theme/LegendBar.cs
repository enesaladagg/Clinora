using System.ComponentModel;
using DevExpress.Utils.Drawing;

namespace Clinora.UI.Theme;

/// <summary>Explains the colours of the calendar in one line.</summary>
[ToolboxItem(false)]
internal sealed class LegendBar : PaintedControl
{
    private IReadOnlyList<(string Text, Color Color)> _entries = [];

    public void Show(IReadOnlyList<(string Text, Color Color)> entries)
    {
        _entries = entries;
        Invalidate();
    }

    protected override void Draw(GraphicsCache cache)
    {
        var x = Px(8);
        var dot = Px(9);
        foreach (var (text, color) in _entries)
        {
            var width = (int)Math.Ceiling(cache.CalcTextSize(text, ClinoraTheme.Meta).Width) + Px(4);
            if (x + dot + Px(6) + width > Width)
            {
                break;
            }

            BadgePainter.Fill(cache, new Rectangle(x, (Height - dot) / 2, dot, dot), Px(3), color);
            DrawText(cache, text, ClinoraTheme.Meta, ClinoraTheme.Muted, new Rectangle(x + dot + Px(6), 0, width, Height));
            x += dot + Px(6) + width + Px(12);
        }
    }
}
