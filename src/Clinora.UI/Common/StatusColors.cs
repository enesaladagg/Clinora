using Clinora.Entities.Enums;

namespace Clinora.UI.Common;

/// <summary>One colour per meaning, shared by the calendar and the lists.</summary>
internal static class StatusColors
{
    private static readonly Color Planned = Color.FromArgb(187, 222, 251);
    private static readonly Color Good = Color.FromArgb(200, 230, 201);
    private static readonly Color Active = Color.FromArgb(255, 224, 130);
    private static readonly Color Done = Color.FromArgb(224, 224, 224);
    // Paused and cancelled work must not look like running or finished work.
    private static readonly Color Paused = Color.FromArgb(225, 190, 231);
    private static readonly Color Withdrawn = Color.FromArgb(207, 196, 192);
    private static readonly Color Serious = Color.FromArgb(255, 204, 128);
    private static readonly Color Bad = Color.FromArgb(255, 205, 210);
    private static readonly Color Critical = Color.FromArgb(239, 154, 154);

    /// <summary>The text colour that stays readable on these backgrounds in every skin.</summary>
    public static readonly Color Text = Color.FromArgb(33, 33, 33);

    /// <summary>Stronger shades for chart bars, where pale backgrounds would disappear.</summary>
    public static Color Strong(TreatmentStatus status) => status switch
    {
        TreatmentStatus.Planned => Color.FromArgb(91, 155, 213),
        TreatmentStatus.InProgress => Color.FromArgb(11, 95, 179),
        TreatmentStatus.Suspended => Color.FromArgb(149, 117, 205),
        TreatmentStatus.Completed => Color.FromArgb(46, 125, 50),
        _ => Color.FromArgb(158, 158, 158),
    };

    /// <summary>Null when the value carries no colour.</summary>
    public static Color? Of(object? value) => value switch
    {
        AppointmentStatus.Scheduled or TreatmentStatus.Planned or SessionStatus.Planned => Planned,
        AppointmentStatus.Confirmed or RiskSeverity.Low or AllergySeverity.Mild => Good,
        TreatmentStatus.Suspended => Paused,
        AppointmentStatus.Cancelled or TreatmentStatus.Cancelled or SessionStatus.Cancelled => Withdrawn,
        AppointmentStatus.CheckedIn or TreatmentStatus.InProgress
            or RiskSeverity.Moderate or AllergySeverity.Moderate => Active,
        AppointmentStatus.Completed or TreatmentStatus.Completed or SessionStatus.Completed => Done,
        RiskSeverity.High => Serious,
        AppointmentStatus.NoShow or SessionStatus.Missed or AllergySeverity.Severe => Bad,
        RiskSeverity.Critical => Critical,
        _ => null,
    };
}
