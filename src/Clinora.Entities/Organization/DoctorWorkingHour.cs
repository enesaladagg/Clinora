using Clinora.Entities.Common;
using Clinora.Entities.People;

namespace Clinora.Entities.Organization;

/// <summary>One weekly working block of a doctor, in clinic local time.</summary>
public sealed class DoctorWorkingHour : BaseEntity
{
    public Guid DoctorId { get; set; }

    public Doctor? Doctor { get; set; }

    public DayOfWeek DayOfWeek { get; set; }

    public TimeOnly StartTime { get; set; }

    public TimeOnly EndTime { get; set; }
}
