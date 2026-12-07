using Clinora.Entities.Enums;
using Clinora.Entities.People;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinora.DataAccess.Configurations;

internal sealed class ClinicStaffConfiguration : PersonConfiguration<ClinicStaff>
{
    protected override string TableName => "clinic_staff";

    protected override void ConfigurePerson(EntityTypeBuilder<ClinicStaff> builder)
        => builder.ToTable(table => table.HasEnumCheck<ClinicStaff, StaffPosition>(TableName, "position"));
}
