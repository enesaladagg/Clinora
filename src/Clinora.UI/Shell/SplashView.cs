using System.ComponentModel;
using DevExpress.Utils.Drawing;

namespace Clinora.UI.Shell;

/// <summary>The start card: logo, name, the step in progress and a thin progress line.</summary>
[ToolboxItem(false)]
internal sealed class SplashView : PaintedControl
{
    private readonly System.Windows.Forms.Timer _clock = new() { Interval = 16 };
    private static readonly Font Wordmark = new("Segoe UI Semibold", 26F);

    private Bitmap? _mark;
    private string _status = string.Empty;
    private string _detail = string.Empty;
    private float _shown;
    private float _target;
    private bool _failed;

    public SplashView()
    {
        _clock.Tick += (_, _) =>
        {
            // The line glides towards the real progress instead of jumping.
            _shown += (_target - _shown) * .12F;
            if (_target - _shown < .002F)
            {
                _shown = _target;
                _clock.Stop();
            }

            Invalidate(new Rectangle(0, Height - Px(60), Width, Px(60)));
        };
    }

    protected override Color Backdrop => ClinoraTheme.Surface;

    public void ShowStep(string status, float progress)
    {
        _failed = false;
        _status = status;
        _detail = string.Empty;
        _target = progress;
        AccessibleName = status;
        _clock.Start();
        Invalidate();
    }

    public void ShowFailure(string status, string detail)
    {
        _failed = true;
        _status = status;
        _detail = detail;
        AccessibleName = status + " " + detail;
        _clock.Stop();
        Invalidate();
    }

    protected override void Draw(GraphicsCache cache)
    {
        var pad = Px(40);
        var size = Px(72);
        if (_mark is null || _mark.Width != size)
        {
            _mark?.Dispose();
            _mark = Common.Branding.CreateMark(size);
        }

        cache.Graphics.DrawImageUnscaled(_mark, pad, Px(40));
        var x = pad + size + Px(18);
        DrawText(cache, "Clinora", Wordmark, ClinoraTheme.Ink, new Rectangle(x - Px(3), Px(36), Width - x, Px(48)));
        DrawText(cache, "Klinik yönetimi ve tedavi takibi", ClinoraTheme.Body, ClinoraTheme.Muted, new Rectangle(x, Px(84), Width - x, Px(24)));

        if (_failed)
        {
            var box = new Rectangle(pad, Px(136), Width - pad * 2, Px(84));
            BadgePainter.Fill(cache, box, Px(8), Tone.Danger.Back);
            DrawIcon(cache, "warning", Tone.Danger.Fore, new Rectangle(box.X + Px(14), box.Y + Px(14), Px(22), Px(22)));
            DrawText(cache, _status, ClinoraTheme.BodyStrong, Tone.Danger.Fore, new Rectangle(box.X + Px(46), box.Y + Px(10), box.Width - Px(58), Px(24)));
            DrawText(cache, _detail, ClinoraTheme.Meta, Tone.Danger.Fore,
                new Rectangle(box.X + Px(46), box.Y + Px(34), box.Width - Px(58), Px(46)), StringAlignment.Near, wrap: true);
            return;
        }

        DrawText(cache, _status, ClinoraTheme.Body, ClinoraTheme.Text, new Rectangle(pad, Height - Px(84), Width - pad * 2, Px(24)));
        DrawText(cache, $"Sürüm {Common.Branding.Version}", ClinoraTheme.Meta, ClinoraTheme.Muted, new Rectangle(pad, Height - Px(36), Width - pad * 2, Px(20)));
        var track = new Rectangle(pad, Height - Px(52), Width - pad * 2, Px(4));
        BadgePainter.Fill(cache, track, track.Height / 2F, ClinoraTheme.Border);
        if (_shown > 0)
        {
            BadgePainter.Fill(
                cache, track with { Width = Math.Max(track.Height, (int)(track.Width * _shown)) }, track.Height / 2F, ClinoraTheme.Primary);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _clock.Dispose();
            _mark?.Dispose();
        }

        base.Dispose(disposing);
    }
}
