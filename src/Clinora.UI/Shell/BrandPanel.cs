using System.ComponentModel;
using Clinora.UI.Common;
using DevExpress.Utils.Drawing;

namespace Clinora.UI.Shell;

/// <summary>The left half of the sign-in window: who we are, what it does and whether the system is up.</summary>
[ToolboxItem(false)]
internal sealed class BrandPanel : PaintedControl
{
    private static readonly Font Wordmark = new("Segoe UI Semibold", 20F);
    private static readonly Font Promise = new("Segoe UI Semibold", 21F);
    private static readonly Color Quiet = Color.FromArgb(190, 220, 224);
    private static readonly (string Icon, string Text)[] Points =
    [
        ("calendar", "Çakışmasız randevu ve günlük hasta akışı"),
        ("shield", "Reçetede anında alerji ve ilaç uyarısı"),
        ("sparkle", "Hekim onayıyla çalışan yapay zekâ desteği"),
    ];

    private Bitmap? _mark;
    private bool? _online;

    /// <summary>Null while the first check is still running.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool? Online { get => _online; set => Set(ref _online, value); }

    protected override Color Backdrop => ClinoraTheme.Primary;

    protected override void Draw(GraphicsCache cache)
    {
        var pad = Px(44);
        var width = Width - pad * 2;

        // A quiet pulse line behind the text, taken from the logo.
        var y = Height - Px(150);
        using (var pen = new Pen(Color.FromArgb(38, 255, 255, 255), Px(3)) { LineJoin = System.Drawing.Drawing2D.LineJoin.Round })
        {
            cache.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            cache.Graphics.DrawLines(pen,
            [
                new Point(0, y), new Point(Px(150), y), new Point(Px(172), y - Px(34)), new Point(Px(200), y + Px(40)),
                new Point(Px(226), y - Px(16)), new Point(Px(240), y), new Point(Width, y),
            ]);
        }

        var size = Px(56);
        if (_mark is null || _mark.Width != size)
        {
            _mark?.Dispose();
            _mark = Branding.CreateMark(size);
        }

        cache.Graphics.DrawImageUnscaled(_mark, pad, Px(44));
        DrawText(cache, "Clinora", Wordmark, Color.White, new Rectangle(pad + size + Px(14), Px(44), width - size, size));

        DrawText(cache, "Kliniğin bütün günü,\ntek ekranda.", Promise, Color.White,
            new Rectangle(pad - Px(2), Px(132), width, Px(90)), StringAlignment.Near, wrap: true);

        var row = Px(246);
        foreach (var (icon, text) in Points)
        {
            DrawIcon(cache, icon, Quiet, new Rectangle(pad, row, Px(20), Px(20)));
            DrawText(cache, text, ClinoraTheme.Body, Color.White, new Rectangle(pad + Px(32), row - Px(3), width - Px(32), Px(26)));
            row += Px(36);
        }

        var (dot, status) = _online switch
        {
            true => (Color.FromArgb(74, 222, 128), "Sistem çevrimiçi"),
            false => (Color.FromArgb(252, 165, 165), "Veritabanına ulaşılamıyor"),
            _ => (Quiet, "Bağlantı denetleniyor…"),
        };
        var bottom = Height - Px(48);
        BadgePainter.Fill(cache, new Rectangle(pad, bottom + Px(7), Px(9), Px(9)), Px(5), dot);
        DrawText(cache, status, ClinoraTheme.Meta, Color.White, new Rectangle(pad + Px(18), bottom, width / 2 + Px(40), Px(24)));
        DrawText(cache, $"Sürüm {Branding.Version}", ClinoraTheme.Meta, Quiet, new Rectangle(Width - pad - Px(66), bottom, Px(80), Px(24)));
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _mark?.Dispose();
        }

        base.Dispose(disposing);
    }
}
