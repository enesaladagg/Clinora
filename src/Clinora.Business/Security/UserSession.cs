using Clinora.Business.Common;
using Clinora.Entities.Common;
using Clinora.Entities.Enums;

namespace Clinora.Business.Security;

public sealed record UserSession(
    Guid UserId, string Username, string DisplayName, UserRole Role, Guid? DoctorId, Guid? StaffId);

public enum Permission
{
    ManageOrganization,
    ViewPatients,
    EditPatients,
    ManageAppointments,
    ViewClinical,
    EditClinical,
    UseAi,
    ViewAiReports,
    ViewDashboard,
    ManageOwnAccount,
    ViewAuditLog,
}

/// <summary>The signed-in user and what that user may do.</summary>
public interface IUserSessionContext : ICurrentUser
{
    UserSession? Current { get; }

    bool Has(Permission permission);

    /// <summary>Returns the session or throws when the permission is missing.</summary>
    UserSession Demand(Permission permission);
}

internal sealed class UserSessionContext : IUserSessionContext
{
    private static readonly Dictionary<UserRole, HashSet<Permission>> RolePermissions = new()
    {
        // Runs the clinic, but does not treat patients: medical records are not the administrator's business.
        [UserRole.Admin] =
        [
            Permission.ManageOrganization, Permission.ViewPatients, Permission.EditPatients,
            Permission.ManageAppointments, Permission.ViewDashboard, Permission.ManageOwnAccount, Permission.ViewAuditLog,
        ],
        [UserRole.Doctor] =
        [
            Permission.ViewPatients, Permission.EditPatients, Permission.ManageAppointments,
            Permission.ViewClinical, Permission.EditClinical, Permission.UseAi,
            Permission.ViewAiReports, Permission.ViewDashboard, Permission.ManageOwnAccount,
        ],
        [UserRole.Receptionist] =
        [
            Permission.ViewPatients, Permission.EditPatients, Permission.ManageAppointments, Permission.ManageOwnAccount,
        ],
    };

    public UserSession? Current { get; private set; }

    public Guid? UserId => Current?.UserId;

    public bool Has(Permission permission)
        => Current is not null && RolePermissions[Current.Role].Contains(permission);

    public UserSession Demand(Permission permission)
        => Has(permission) ? Current! : throw new AccessDeniedException();

    public void SignIn(UserSession session) => Current = session;

    public void SignOut() => Current = null;
}
