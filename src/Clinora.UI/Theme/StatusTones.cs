using Clinora.Entities.Enums;

namespace Clinora.UI.Theme;

/// <summary>A soft background with a dark text of the same hue; every pair passes 4.5:1 contrast.</summary>
internal sealed record Tone(Color Back, Color Fore)
{
    public static readonly Tone Success = new(Color.FromArgb(220, 245, 233), Color.FromArgb(4, 98, 68));
    public static readonly Tone Warning = new(Color.FromArgb(254, 240, 205), Color.FromArgb(138, 66, 8));
    public static readonly Tone Danger = new(Color.FromArgb(253, 228, 226), Color.FromArgb(160, 32, 32));
    public static readonly Tone Info = new(Color.FromArgb(222, 240, 252), Color.FromArgb(3, 84, 130));
    public static readonly Tone Brand = new(ClinoraTheme.PrimaryTint, ClinoraTheme.Primary);
    public static readonly Tone Violet = new(Color.FromArgb(236, 233, 252), Color.FromArgb(76, 60, 168));
    public static readonly Tone Neutral = new(Color.FromArgb(236, 240, 245), Color.FromArgb(71, 85, 105));
}

/// <summary>One tone per meaning, shared by tables, the calendar and the charts.</summary>
internal static class StatusTones
{
    /// <summary>Null when the value carries no status.</summary>
    public static Tone? Of(object? value) => value switch
    {
        AppointmentStatus.Scheduled or TreatmentStatus.Planned or SessionStatus.Planned => Tone.Info,
        // Next to "planned" in blue and "completed" in green, teal could not be told apart in the calendar.
        AppointmentStatus.Confirmed => Tone.Violet,
        TreatmentStatus.InProgress => Tone.Brand,
        AppointmentStatus.CheckedIn or TreatmentStatus.Suspended => Tone.Warning,
        AppointmentStatus.Completed or TreatmentStatus.Completed or SessionStatus.Completed => Tone.Success,
        AppointmentStatus.NoShow or SessionStatus.Missed => Tone.Danger,
        AppointmentStatus.Cancelled or TreatmentStatus.Cancelled or SessionStatus.Cancelled => Tone.Neutral,
        LabFlag.Low or LabFlag.High => Tone.Danger,
        LabFlag.Normal or LabOrderStatus.Completed => Tone.Success,
        LabOrderStatus.Requested => Tone.Info,
        LabOrderStatus.Cancelled => Tone.Neutral,
        ImagingStatus.Requested => Tone.Info,
        ImagingStatus.Reported => Tone.Success,
        ImagingStatus.Cancelled => Tone.Neutral,
        RiskSeverity.Low or AllergySeverity.Mild => Tone.Success,
        RiskSeverity.Moderate or AllergySeverity.Moderate => Tone.Warning,
        RiskSeverity.High or RiskSeverity.Critical or AllergySeverity.Severe => Tone.Danger,
        // Only what an administrator should notice; the everyday lines of the log stay plain.
        AuditAction.SignInFailed => Tone.Danger,
        AuditAction.Deleted => Tone.Warning,
        _ => null,
    };

    /// <summary>The lively colour of an appointment status for small marks, where the dark text colours look alike.</summary>
    public static Color Mark(AppointmentStatus status) => status switch
    {
        AppointmentStatus.Scheduled => Color.FromArgb(14, 132, 209),
        AppointmentStatus.Confirmed => Color.FromArgb(124, 92, 224),
        AppointmentStatus.CheckedIn => Color.FromArgb(217, 119, 6),
        AppointmentStatus.Completed => Color.FromArgb(22, 163, 110),
        AppointmentStatus.NoShow => Color.FromArgb(214, 56, 56),
        _ => ClinoraTheme.Slate,
    };

    /// <summary>The solid colour of a plan status for chart bars.</summary>
    public static Color Strong(TreatmentStatus status) => status switch
    {
        TreatmentStatus.Planned => ClinoraTheme.Sky,
        TreatmentStatus.InProgress => ClinoraTheme.Primary,
        TreatmentStatus.Suspended => ClinoraTheme.Amber,
        TreatmentStatus.Completed => ClinoraTheme.Emerald,
        _ => ClinoraTheme.Slate,
    };
}
