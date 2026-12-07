using Clinora.Entities.Common;
using Clinora.Entities.Enums;

namespace Clinora.Entities.People;

public sealed class ClinicStaff : Person
{
    public StaffPosition Position { get; set; }

    public DateOnly HireDate { get; set; }

    public override string RoleTitle => Position switch
    {
        StaffPosition.Manager => "Klinik Yöneticisi",
        StaffPosition.Receptionist => "Hasta Kabul",
        StaffPosition.Nurse => "Hemşire",
        StaffPosition.Technician => "Teknisyen",
        _ => "Personel",
    };

    public override string DisplayName => $"{FullName} ({RoleTitle})";
}
