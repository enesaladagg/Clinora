using Clinora.Entities.Common;
using Clinora.Entities.Enums;

namespace Clinora.Entities.People;

/// <summary>Login account linked to exactly one doctor or one staff member.</summary>
public sealed class UserAccount : BaseEntity
{
    public const int MaxFailedLogins = 5;

    public static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(5);

    public string Username { get; set; } = string.Empty;

    public string PasswordHash { get; set; } = string.Empty;

    public UserRole Role { get; set; }

    public Guid? DoctorId { get; set; }

    public Doctor? Doctor { get; set; }

    public Guid? StaffId { get; set; }

    public ClinicStaff? Staff { get; set; }

    public int FailedLoginCount { get; private set; }

    public DateTime? LockedUntil { get; private set; }

    public bool IsLocked(DateTime nowUtc) => LockedUntil > nowUtc;

    public void RegisterFailedLogin(DateTime nowUtc)
    {
        FailedLoginCount++;
        if (FailedLoginCount >= MaxFailedLogins)
        {
            LockedUntil = nowUtc.Add(LockoutDuration);
            FailedLoginCount = 0;
        }
    }

    public void RegisterSuccessfulLogin()
    {
        FailedLoginCount = 0;
        LockedUntil = null;
    }
}
