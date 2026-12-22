using System.ComponentModel;
using DevExpress.Utils.Drawing;
using DevExpress.XtraEditors;

namespace Clinora.UI.Theme;

/// <summary>Base of the small self-drawn controls: flicker free and repainted when a value changes.</summary>
[ToolboxItem(false)]
internal abstract class PaintedControl : XtraUserControl
{
    protected PaintedControl()
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.ResizeRedraw | ControlStyles.UserPaint,
            true);
        SetStyle(ControlStyles.Selectable, false);
        TabStop = false;
    }

    protected int Px(int logical) => LogicalToDeviceUnits(logical);

    protected void Set<T>(ref T field, T value)
    {
        if (!EqualityComparer<T>.Default.Equals(field, value))
        {
            field = value;
            Invalidate();
        }
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        using var brush = new SolidBrush(Backdrop);
        e.Graphics.FillRectangle(brush, ClientRectangle);
    }

    protected virtual Color Backdrop => ClinoraTheme.Canvas;

    protected override void OnPaint(PaintEventArgs e)
    {
        using var cache = new GraphicsCache(e);
        Draw(cache);
    }

    protected abstract void Draw(GraphicsCache cache);

    protected static void DrawText(
        GraphicsCache cache, string text, Font font, Color color, Rectangle bounds,
        StringAlignment vertical = StringAlignment.Center, bool wrap = false)
    {
        using var format = new StringFormat(wrap ? 0 : StringFormatFlags.NoWrap)
        {
            LineAlignment = vertical,
            Trimming = StringTrimming.EllipsisCharacter,
        };
        cache.DrawString(text, font, cache.GetSolidBrush(color), bounds, format);
    }

    protected static void DrawIcon(GraphicsCache cache, string shape, Color color, Rectangle bounds)
        => cache.DrawSvgImage(Icons.Get(shape, color), bounds, null);
}
