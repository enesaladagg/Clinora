using Clinora.Entities.Common;
using Clinora.Entities.Organization;
using Clinora.Entities.Scheduling;

namespace Clinora.Entities.People;

public sealed class Doctor : Person
{
    public Guid DepartmentId { get; set; }

    public Department? Department { get; set; }

    /// <summary>Academic or professional title, for example "Uzm. Dr.".</summary>
    public string Title { get; set; } = "Dr.";

    public string DiplomaNumber { get; set; } = string.Empty;

    public ICollection<DoctorWorkingHour> WorkingHours { get; } = new List<DoctorWorkingHour>();

    public ICollection<Appointment> Appointments { get; } = new List<Appointment>();

    public override string RoleTitle => "Hekim";

    public override string DisplayName => $"{Title} {FullName}";
}
