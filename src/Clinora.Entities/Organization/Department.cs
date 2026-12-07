using Clinora.Entities.Common;
using Clinora.Entities.People;

namespace Clinora.Entities.Organization;

public sealed class Department : BaseEntity
{
    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    /// <summary>True when the department runs multi-session therapy plans.</summary>
    public bool SupportsMultiSession { get; set; }

    public int DefaultAppointmentMinutes { get; set; } = 20;

    public int ColorArgb { get; set; }

    public ICollection<Doctor> Doctors { get; } = new List<Doctor>();
}
