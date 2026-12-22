using System.ComponentModel;
using DevExpress.Utils.Drawing;

namespace Clinora.UI.Shell;

/// <summary>Who is signed in: initials, name and role. Works like a button and opens the account menu.</summary>
[ToolboxItem(false)]
internal sealed class UserBadge : PaintedControl
{
    private string _name = string.Empty;
    private string _role = string.Empty;
    private Bitmap? _avatar;
    private bool _hot;

    public UserBadge()
    {
        SetStyle(ControlStyles.Selectable, true);
        TabStop = true;
        Cursor = Cursors.Hand;
        AccessibleRole = AccessibleRole.ButtonMenu;
    }

    public void ShowUser(string name, string role)
    {
        _name = name;
        _role = role;
        _avatar?.Dispose();
        _avatar = null;
        AccessibleName = $"{name}, {role}";
        Invalidate();
    }

    protected override Color Backdrop => ClinoraTheme.Surface;

    protected override void Draw(GraphicsCache cache)
    {
        if (_hot || Focused)
        {
            BadgePainter.Fill(cache, ClientRectangle, Px(8), ClinoraTheme.Canvas, Focused ? ClinoraTheme.Primary : null);
        }

        var size = Px(36);
        _avatar ??= BadgePainter.Avatar(_name, size, ClinoraTheme.PrimaryTint, ClinoraTheme.Primary);
        cache.Graphics.DrawImageUnscaled(_avatar, Px(6), (Height - size) / 2);
        var x = Px(14) + size;
        var width = Width - x - Px(22);
        DrawText(cache, _name, ClinoraTheme.BodyStrong, ClinoraTheme.Ink, new Rectangle(x, Height / 2 - Px(19), width, Px(20)));
        DrawText(cache, _role, ClinoraTheme.Meta, ClinoraTheme.Muted, new Rectangle(x, Height / 2, width, Px(18)));
        DrawIcon(cache, "chevron", ClinoraTheme.Muted, new Rectangle(Width - Px(20), (Height - Px(14)) / 2, Px(14), Px(14)));
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        _hot = true;
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hot = false;
        Invalidate();
    }

    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        Invalidate();
    }

    protected override void OnLostFocus(EventArgs e)
    {
        base.OnLostFocus(e);
        Invalidate();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode is Keys.Enter or Keys.Space or Keys.Down)
        {
            OnClick(EventArgs.Empty);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _avatar?.Dispose();
        }

        base.Dispose(disposing);
    }
}
