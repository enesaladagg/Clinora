using System.ComponentModel;
using DevExpress.Utils.Drawing;

namespace Clinora.UI.Theme;

/// <summary>One key figure: a soft icon badge, the number and what it counts.</summary>
[ToolboxItem(false)]
internal sealed class KpiCard : PaintedControl
{
    private string _icon = "dashboard";
    private string _value = "—";
    private string _caption = string.Empty;
    private Color _accent = ClinoraTheme.Primary;
    private bool _alert;

    [DefaultValue("dashboard")]
    public string IconShape { get => _icon; set => Set(ref _icon, value); }

    [DefaultValue("—")]
    public string Value { get => _value; set { Set(ref _value, value); Describe(); } }

    [DefaultValue("")]
    public string Caption { get => _caption; set { Set(ref _caption, value); Describe(); } }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color Accent { get => _accent; set => Set(ref _accent, value); }

    /// <summary>Shows the number in the warning colour.</summary>
    [DefaultValue(false)]
    public bool Alert { get => _alert; set => Set(ref _alert, value); }

    private void Describe() => AccessibleName = $"{_caption}: {_value}";

    protected override void Draw(GraphicsCache cache)
    {
        BadgePainter.Fill(cache, ClientRectangle, Px(10), ClinoraTheme.Surface, ClinoraTheme.Border);

        var badge = Px(42);
        var left = Px(16);
        var square = new Rectangle(left, (Height - badge) / 2, badge, badge);
        BadgePainter.Fill(cache, square, Px(12), Soften(_accent));
        var icon = Px(22);
        DrawIcon(cache, _icon, _accent, new Rectangle(square.X + (badge - icon) / 2, square.Y + (badge - icon) / 2, icon, icon));

        var x = square.Right + Px(14);
        var number = (int)Math.Ceiling(cache.CalcTextSize("0", ClinoraTheme.Figure).Height);
        var text = (int)Math.Ceiling(cache.CalcTextSize("A", ClinoraTheme.Meta).Height);
        var top = (Height - number - text + Px(4)) / 2;
        DrawText(cache, _value, ClinoraTheme.Figure, _alert ? ClinoraTheme.Coral : ClinoraTheme.Ink,
            new Rectangle(x - Px(2), top, Width - x - Px(4), number));
        DrawText(cache, _caption, ClinoraTheme.Meta, ClinoraTheme.Muted,
            new Rectangle(x, top + number - Px(4), Width - x - Px(6), text + Px(2)));
    }

    private static Color Soften(Color color) => Color.FromArgb(
        255 - (255 - color.R) / 9, 255 - (255 - color.G) / 9, 255 - (255 - color.B) / 9);
}
