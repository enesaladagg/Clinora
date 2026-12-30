using Clinora.Entities.Common;
using DevExpress.XtraEditors;

namespace Clinora.UI.Common;

internal static class Prompts
{
    /// <summary>Asks for a mandatory text, usually a justification; null when the user gives up.</summary>
    public static string? AskReason(IWin32Window? owner, string title, string prompt = "Gerekçe")
    {
        var hint = prompt;
        while (true)
        {
            var answer = XtraInputBox.Show(new XtraInputBoxArgs
            {
                Owner = owner,
                Caption = title,
                Prompt = hint,
                DefaultResponse = string.Empty,
            })?.ToString();

            if (answer is null || !string.IsNullOrWhiteSpace(answer))
            {
                return answer?.Trim();
            }

            // An empty answer is not the same as giving up, so it is explained and asked again.
            hint = $"{prompt} boş bırakılamaz.";
        }
    }

    /// <summary>Shows and edits only hours and minutes.</summary>
    public static void UseHourMinute(TimeEdit editor)
    {
        editor.Properties.MaskSettings.Set("mask", "HH:mm");
        editor.Properties.UseMaskAsDisplayFormat = true;
    }

    /// <summary>Converts a clinic local date and time chosen in editors into UTC.</summary>
    public static DateTime ToUtc(object? date, object? time)
    {
        var day = date is DateTime d ? DateOnly.FromDateTime(d) : DateOnly.FromDateTime(DateTime.Today);
        var clock = time switch
        {
            DateTime t => TimeOnly.FromDateTime(t),
            TimeSpan s => TimeOnly.FromTimeSpan(s),
            _ => new TimeOnly(9, 0),
        };
        return ClinicTime.ToUtc(day, new TimeOnly(clock.Hour, clock.Minute));
    }
}
