using Clinora.Entities.Enums;
using Clinora.Entities.People;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinora.DataAccess.Configurations;

internal sealed class UserAccountConfiguration : BaseEntityConfiguration<UserAccount>
{
    protected override void ConfigureEntity(EntityTypeBuilder<UserAccount> builder)
    {
        builder.ToTable("user_accounts", table =>
        {
            table.HasEnumCheck<UserAccount, UserRole>("user_accounts", "role");
            table.HasCheckConstraint("ck_user_accounts_owner", "num_nonnulls(doctor_id, staff_id) = 1");
        });

        builder.Property(u => u.Username).HasMaxLength(40).IsRequired();
        builder.Property(u => u.PasswordHash).HasMaxLength(200).IsRequired();

        builder.HasIndex(u => u.Username).IsUnique().HasFilter(NotDeleted);
        builder.HasIndex(u => u.DoctorId).IsUnique().HasFilter(NotDeleted);
        builder.HasIndex(u => u.StaffId).IsUnique().HasFilter(NotDeleted);

        builder.HasOne(u => u.Doctor).WithMany()
            .HasForeignKey(u => u.DoctorId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(u => u.Staff).WithMany()
            .HasForeignKey(u => u.StaffId).OnDelete(DeleteBehavior.Restrict);
    }
}
