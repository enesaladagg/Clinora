using System.IO;
using System.Text;
using DevExpress.Utils.Svg;
using DevExpress.XtraEditors;

namespace Clinora.UI.Theme;

/// <summary>
/// Line icons of the application, drawn here so that no image files are needed. Buttons get theirs
/// by name, which keeps the designer files free of image data.
/// </summary>
internal static class Icons
{
    private static readonly Color Neutral = ClinoraTheme.Slate;
    private static readonly Color Accent = ClinoraTheme.Primary;
    private static readonly Color Danger = ClinoraTheme.Coral;
    private static readonly Color Success = ClinoraTheme.Emerald;

    private static readonly Dictionary<string, string> Shapes = new()
    {
        ["dashboard"] = "M4 4h7v7H4z M13 4h7v4h-7z M13 11h7v9h-7z M4 14h7v6H4z",
        ["patients"] = "M9 11a3.5 3.5 0 1 0 0-7 3.5 3.5 0 0 0 0 7z M3 20c0-3.5 2.7-6 6-6s6 2.500 6 6 M16 4.500a3.5 3.5 0 0 1 0 6.500 M18 14.500c2 .9 3 3 3 5.500",
        ["calendar"] = "M4 6h16v14H4z M4 10h16 M8 3v5 M16 3v5",
        ["clipboard"] = "M8 5H5v16h14V5h-3 M8 3h8v4H8z M12 11v6 M9 14h6",
        ["sparkle"] = "M12 3l2.200 6.800L21 12l-6.800 2.200L12 21l-2.200-6.800L3 12l6.800-2.200z",
        ["doctor"] = "M12 11a4 4 0 1 0 0-8 4 4 0 0 0 0 8z M5 21c0-4 3-7 7-7s7 3 7 7 M12 16v4 M10 18h4",
        ["building"] = "M5 21V4h10v17 M15 9h4v12 M3 21h18 M8 8h4 M8 12h4 M8 16h4",
        ["staff"] = "M4 7h16v13H4z M9 7V4h6v3 M12 11v5 M9.500 13.500h5",
        ["plus"] = "M12 5v14 M5 12h14",
        ["minus"] = "M5 12h14",
        ["edit"] = "M4 20h4L19 9l-4-4L4 16z M13 7l4 4",
        ["trash"] = "M5 7h14 M10 7V4h4v3 M7 7l1 13h8l1-13",
        ["refresh"] = "M19 12a7 7 0 1 1-2-4.900 M17 3v4.500h-4.500",
        ["check"] = "M5 12.500l4.500 4.500L19 7",
        ["close"] = "M6 6l12 12 M18 6L6 18",
        ["ban"] = "M12 21a9 9 0 1 0 0-18 9 9 0 0 0 0 18z M6 6l12 12",
        ["play"] = "M7 5l12 7-12 7z",
        ["pause"] = "M8 5v14 M16 5v14",
        ["open"] = "M4 7h6l2 3h8v9H4z",
        ["settings"] = "M4 7h9 M17 7h3 M13 4v6 M4 17h3 M11 17h9 M7 14v6",
        ["key"] = "M8 15a4 4 0 1 0 0-8 4 4 0 0 0 0 8z M12 11h9 M18 11v4 M15 11v3",
        ["logout"] = "M14 4H5v16h9 M10 12h11 M17 8l4 4-4 4",
        ["login"] = "M10 4h9v16h-9 M3 12h11 M10 8l4 4-4 4",
        ["tabs"] = "M4 5h16v14H4z M9 10l6 5 M15 10l-6 5",
        ["pdf"] = "M6 3h8l4 4v14H6z M12 10v7 M9 14.500l3 3 3-3",
        ["document"] = "M6 3h8l4 4v14H6z M9 12h6 M9 16h6",
        ["user"] = "M12 12a4 4 0 1 0 0-8 4 4 0 0 0 0 8z M4.500 20c.8-3.500 3.800-6 7.500-6s6.700 2.500 7.500 6",
        ["lock"] = "M6 11h12v9H6z M8.500 11V8a3.500 3.500 0 0 1 7 0v3 M12 15v2",
        ["eye"] = "M2.500 12S6 5.500 12 5.500 21.500 12 21.500 12 18 18.500 12 18.500 2.500 12 2.500 12z M12 15a3 3 0 1 0 0-6 3 3 0 0 0 0 6z",
        ["eye-off"] = "M4 4l16 16 M10 6c.6-.3 1.300-.5 2-.5 6 0 9.500 6.500 9.500 6.500s-.9 1.700-2.600 3.400 M6.500 7.700C4 9.500 2.500 12 2.500 12S6 18.500 12 18.500c1.600 0 3-.5 4.200-1.200 M9.900 9.900a3 3 0 0 0 4.200 4.200",
        ["shield"] = "M12 3l8 3v6c0 5-3.500 8-8 9-4.500-1-8-4-8-9V6z M12 8v5 M12 16v.500",
        ["warning"] = "M12 4l9 16H3z M12 10v4.500 M12 17v.500",
        ["info"] = "M12 21a9 9 0 1 0 0-18 9 9 0 0 0 0 18z M12 11v5.500 M12 7.500v.500",
        ["today"] = "M12 21a9 9 0 1 0 0-18 9 9 0 0 0 0 18z M12 7v5.500l3.500 2",
        ["chevron"] = "M7 10l5 5 5-5",
        ["search"] = "M11 18a7 7 0 1 0 0-14 7 7 0 0 0 0 14z M16 16l4.500 4.500",
        ["menu"] = "M4 7h16 M4 12h16 M4 17h16",
        ["export"] = "M12 15V4 M8 8l4-4 4 4 M5 13v7h14v-7",
        ["scan"] = "M4 4h16v16H4z M12 7v10 M9 9h6 M8 12h8 M9 15h6",
        ["flask"] = "M10 3v6L5 18.500A1.700 1.700 0 0 0 6.500 21h11a1.700 1.700 0 0 0 1.500-2.500L14 9V3 M8.500 3h7 M7.500 15h9",
        ["minus"] = "M5 12h14",
        ["fit"] = "M4 9V4h5 M15 4h5v5 M20 15v5h-5 M9 20H4v-5",
        ["inbox"] = "M4 13l3-8h10l3 8v6H4z M4 13h5l1.500 2.500h3L15 13h5",
    };

    private static readonly Dictionary<string, (string Shape, Color Color)> Buttons = new()
    {
        ["btnNew"] = ("plus", Accent),
        ["btnNewPlan"] = ("plus", Accent),
        ["btnPrescribe"] = ("plus", Accent),
        ["btnLabOrder"] = ("plus", Accent),
        ["btnLabResult"] = ("flask", Accent),
        ["btnLabCancel"] = ("ban", Danger),
        ["btnImagingOrder"] = ("plus", Accent),
        ["btnImagingReport"] = ("document", Accent),
        ["btnImagingCancel"] = ("ban", Danger),
        ["btnImagingPdf"] = ("pdf", Neutral),
        ["btnImageAdd"] = ("plus", Accent),
        ["btnImageRemove"] = ("trash", Danger),
        ["btnImageOpen"] = ("search", Neutral),
        ["btnZoomIn"] = ("plus", Accent),
        ["btnZoomOut"] = ("minus", Accent),
        ["btnFit"] = ("fit", Neutral),
        ["btnSchedule"] = ("calendar", Accent),
        ["btnEdit"] = ("edit", Neutral),
        ["btnOpen"] = ("open", Neutral),
        ["btnExamine"] = ("clipboard", Accent),
        ["btnAppointment"] = ("calendar", Accent),
        ["btnCheckIn"] = ("login", Accent),
        ["btnNoShow"] = ("ban", Neutral),
        ["btnRefresh"] = ("refresh", Neutral),
        ["btnSave"] = ("check", Accent),
        ["btnAiApply"] = ("check", Accent),
        ["btnComplete"] = ("check", Success),
        ["btnSessionDone"] = ("check", Accent),
        ["btnReview"] = ("check", Accent),
        ["btnCancel"] = ("close", Neutral),
        ["btnClose"] = ("close", Neutral),
        ["btnAiClose"] = ("close", Neutral),
        ["btnExit"] = ("close", Neutral),
        ["btnDelete"] = ("trash", Danger),
        ["btnRemove"] = ("trash", Danger),
        ["btnRemoveAllergies"] = ("trash", Danger),
        ["btnRemoveConditions"] = ("trash", Danger),
        ["btnRemoveHours"] = ("trash", Danger),
        ["btnRemoveMedications"] = ("trash", Danger),
        ["btnCancelRecord"] = ("ban", Danger),
        ["btnSessionCancel"] = ("ban", Danger),
        ["btnSessionCount"] = ("edit", Neutral),
        ["btnAiCancel"] = ("ban", Danger),
        ["btnRevoke"] = ("ban", Danger),
        ["btnSessionMissed"] = ("ban", Neutral),
        ["btnStart"] = ("play", Accent),
        ["btnResume"] = ("play", Accent),
        ["btnSuspend"] = ("pause", Neutral),
        ["btnAccount"] = ("key", Neutral),
        ["btnSignIn"] = ("login", Accent),
        ["btnCopilot"] = ("sparkle", Accent),
        ["btnAiSummary"] = ("document", Accent),
        ["btnAiOpinion"] = ("sparkle", Accent),
        ["btnAiPending"] = ("sparkle", Accent),
        ["btnPreviewAi"] = ("sparkle", Accent),
        ["btnAiNote"] = ("sparkle", Accent),
        ["btnAiEpicrisis"] = ("sparkle", Accent),
        ["btnAiParse"] = ("edit", Accent),
        ["btnAiRisk"] = ("shield", Accent),
        ["btnCheck"] = ("shield", Accent),
        ["btnAiCare"] = ("clipboard", Accent),
        ["btnDraft"] = ("document", Neutral),
        ["btnPrescriptionPdf"] = ("pdf", Neutral),
        ["btnLabPdf"] = ("pdf", Neutral),
        ["btnEpicrisisPdf"] = ("pdf", Neutral),
    };

    private static readonly Dictionary<(string, Color), SvgImage> Cache = [];

    public static SvgImage Get(string shape) => Get(shape, Accent);

    public static SvgImage Get(string shape, Color color)
    {
        if (!Cache.TryGetValue((shape, color), out var image))
        {
            var svg = "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 24 24\">" +
                $"<path d=\"{Shapes[shape]}\" fill=\"none\" stroke=\"{ClinoraTheme.Hex(color)}\" stroke-width=\"1.8\" " +
                "stroke-linecap=\"round\" stroke-linejoin=\"round\"/></svg>";
            using var stream = new MemoryStream(Encoding.UTF8.GetBytes(svg));
            Cache[(shape, color)] = image = SvgImage.FromStream(stream);
        }

        return image;
    }

    /// <summary>Draws a known button's icon in another colour, e.g. white on a filled button.</summary>
    public static void Recolor(SimpleButton button, Color color)
    {
        if (Buttons.TryGetValue(button.Name, out var icon))
        {
            button.ImageOptions.SvgImage = Get(icon.Shape, color);
        }
    }

    /// <summary>Gives every known button below <paramref name="root"/> its icon.</summary>
    public static void Decorate(Control root)
    {
        foreach (Control child in root.Controls)
        {
            if (child is SimpleButton button && Buttons.TryGetValue(button.Name, out var icon))
            {
                button.ImageOptions.SvgImage = Get(icon.Shape, icon.Color);
                button.ImageOptions.SvgImageSize = new Size(16, 16);
                button.ImageOptions.ImageToTextAlignment = ImageAlignToText.LeftCenter;
                button.ImageOptions.ImageToTextIndent = 6;
            }

            Decorate(child);
        }
    }
}
