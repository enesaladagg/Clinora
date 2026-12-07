using Clinora.Entities.Enums;

namespace Clinora.Business.Dtos;

public sealed record DepartmentDto(
    Guid Id, string Code, string Name, bool SupportsMultiSession, int DefaultAppointmentMinutes,
    int ColorArgb, int DoctorCount, uint Version);

public sealed class DepartmentEditModel
{
    public Guid? Id { get; set; }

    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public bool SupportsMultiSession { get; set; }

    public int DefaultAppointmentMinutes { get; set; } = 20;

    public int ColorArgb { get; set; }

    public uint Version { get; set; }
}

/// <summary>Identity fields shared by the doctor, staff and patient edit models.</summary>
public abstract class PersonEditModel
{
    public Guid? Id { get; set; }

    public string FirstName { get; set; } = string.Empty;

    public string LastName { get; set; } = string.Empty;

    public string NationalId { get; set; } = string.Empty;

    public DateOnly BirthDate { get; set; }

    public Gender Gender { get; set; }

    public string? Phone { get; set; }

    public string? Email { get; set; }

    public uint Version { get; set; }
}

public sealed record DoctorDto(
    Guid Id, string DisplayName, string FullName, Guid DepartmentId, string DepartmentName,
    string Title, string? Phone, bool HasAccount);

public sealed class WorkingHourModel
{
    public DayOfWeek DayOfWeek { get; set; }

    public TimeOnly StartTime { get; set; }

    public TimeOnly EndTime { get; set; }
}

public sealed class DoctorEditModel : PersonEditModel
{
    public Guid DepartmentId { get; set; }

    public string Title { get; set; } = "Dr.";

    public string DiplomaNumber { get; set; } = string.Empty;

    public List<WorkingHourModel> WorkingHours { get; set; } = [];
}

public sealed record StaffDto(Guid Id, string FullName, string RoleTitle, string? Phone, bool HasAccount);

public sealed class StaffEditModel : PersonEditModel
{
    public StaffPosition Position { get; set; }

    public DateOnly HireDate { get; set; }
}
