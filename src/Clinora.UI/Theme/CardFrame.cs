using System.ComponentModel;
using DevExpress.Utils.Drawing;
using DevExpress.XtraLayout;

namespace Clinora.UI.Theme;

/// <summary>A white card with a heading around any control; every card of a screen looks the same.</summary>
[ToolboxItem(false)]
internal sealed class CardFrame : PaintedControl
{
    private string _title = string.Empty;

    [DefaultValue("")]
    public string Title { get => _title; set { Set(ref _title, value); AccessibleName = value; } }

    /// <summary>Puts the control of a layout item into a card, keeping the item's place in the layout.</summary>
    public static CardFrame Wrap(LayoutControlItem item, string title)
    {
        var inner = item.Control;
        var frame = new CardFrame { Name = "card" + inner.Name, Title = title };
        item.BeginInit();
        item.Control = frame;
        item.EndInit();
        inner.Dock = DockStyle.Fill;
        frame.Controls.Add(inner);
        frame.Arrange();
        return frame;
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Arrange();
    }

    private void Arrange() => Padding = new Padding(Px(14), Px(44), Px(14), Px(12));

    protected override void Draw(GraphicsCache cache)
    {
        BadgePainter.Fill(cache, ClientRectangle, Px(10), ClinoraTheme.Surface, ClinoraTheme.Border);
        DrawText(cache, _title, ClinoraTheme.Section, ClinoraTheme.Ink, new Rectangle(Px(14), Px(10), Width - Px(28), Px(28)));
    }
}
