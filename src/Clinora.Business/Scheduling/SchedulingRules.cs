using Clinora.Business.Dtos;
using Clinora.Entities.Common;
using Clinora.Entities.Organization;

namespace Clinora.Business.Scheduling;

/// <summary>Pure calendar arithmetic. Working hours are clinic local time, intervals are UTC.</summary>
internal static class SchedulingRules
{
    public static bool IsWithinWorkingHours(
        IEnumerable<DoctorWorkingHour> hours, DateTime startUtc, DateTime endUtc)
    {
        var start = ClinicTime.ToLocal(startUtc);
        var end = ClinicTime.ToLocal(endUtc);
        if (start.Date != end.Date)
        {
            return false;
        }

        return hours.Any(h => h.DayOfWeek == start.DayOfWeek
            && TimeOnly.FromDateTime(start) >= h.StartTime
            && TimeOnly.FromDateTime(end) <= h.EndTime);
    }

    /// <summary>Half open intervals: an appointment may start exactly when another ends.</summary>
    public static bool Overlaps(DateTime start, DateTime end, DateTime otherStart, DateTime otherEnd)
        => start < otherEnd && otherStart < end;

    public static IReadOnlyList<TimeSlot> FindFreeSlots(
        IEnumerable<DoctorWorkingHour> hours,
        IReadOnlyCollection<TimeSlot> busy,
        DateOnly date,
        int durationMinutes,
        DateTime notBeforeUtc)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(durationMinutes);

        var slots = new List<TimeSlot>();
        foreach (var block in hours.Where(h => h.DayOfWeek == date.DayOfWeek).OrderBy(h => h.StartTime))
        {
            var blockEnd = ClinicTime.ToUtc(date, block.EndTime);
            for (var start = ClinicTime.ToUtc(date, block.StartTime);
                 start.AddMinutes(durationMinutes) <= blockEnd;
                 start = start.AddMinutes(durationMinutes))
            {
                var end = start.AddMinutes(durationMinutes);
                if (start >= notBeforeUtc && !busy.Any(b => Overlaps(start, end, b.StartAt, b.EndAt)))
                {
                    slots.Add(new TimeSlot(start, end));
                }
            }
        }

        return slots;
    }
}
