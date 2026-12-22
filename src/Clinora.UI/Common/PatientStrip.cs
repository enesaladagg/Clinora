using Clinora.Business.Dtos;
using DevExpress.Utils;
using DevExpress.XtraEditors;

namespace Clinora.UI.Common;

/// <summary>The coloured strip that says who the patient is and what makes a treatment dangerous.</summary>
internal static class PatientStrip
{
    /// <summary>Names and notes are shown as typed, not read as formatting.</summary>
    public static string Plain(string text) => text.Replace("<", "&lt;");

    public static void Show(LabelControl label, MedicalProfile profile, string? patient = null)
    {
        var parts = new List<string>();
        if (patient is not null)
        {
            parts.Add($"<b>{Plain(patient)}</b>");
        }

        if (profile.HasPacemaker)
        {
            parts.Add("<b>KALP PİLİ VAR</b>");
        }

        parts.Add(profile.Allergies.Count == 0
            ? "Alerji: kayıt yok"
            : $"<b>Alerji:</b> {string.Join(", ", profile.Allergies.Select(a => $"{Plain(a.Name)} ({Captions.Of(a.Severity)})"))}");
        if (profile.ChronicConditions.Count > 0)
        {
            parts.Add($"<b>Kronik:</b> {string.Join(", ", profile.ChronicConditions.Select(Plain))}");
        }

        if (profile.CurrentMedications.Count > 0)
        {
            parts.Add($"<b>Kullandığı:</b> {string.Join(", ", profile.CurrentMedications.Select(Plain))}");
        }

        var dangerous = profile.HasPacemaker || profile.Allergies.Count > 0;
        var tone = dangerous ? Tone.Danger : profile.HasWarnings ? Tone.Warning : Tone.Success;
        Paint(label, tone, dangerous || profile.HasWarnings ? "warning" : "shield");
        label.Text = string.Join("      ", parts);
        label.ToolTip = string.Join(Environment.NewLine, parts).Replace("<b>", string.Empty).Replace("</b>", string.Empty);
    }

    /// <summary>A filled line with an icon in front of the text.</summary>
    public static void Paint(LabelControl label, Tone tone, string icon)
    {
        label.AllowHtmlString = true;
        label.Appearance.BackColor = tone.Back;
        label.Appearance.ForeColor = tone.Fore;
        label.ImageOptions.SvgImage = Icons.Get(icon, tone.Fore);
        label.ImageOptions.SvgImageSize = new Size(20, 20);
        label.ImageAlignToText = ImageAlignToText.LeftCenter;
        label.IndentBetweenImageAndText = label.LogicalToDeviceUnits(8);
        label.Appearance.TextOptions.VAlignment = VertAlignment.Center;
        label.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
        label.Appearance.Options.UseBackColor = true;
        label.Appearance.Options.UseForeColor = true;
        label.Appearance.Options.UseTextOptions = true;
        label.Padding = new System.Windows.Forms.Padding(label.LogicalToDeviceUnits(12), 2, 8, 2);
    }
}
