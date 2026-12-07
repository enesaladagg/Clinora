using Clinora.Business.Common;
using Clinora.Business.Security;
using Clinora.DataAccess.UnitOfWork;
using Clinora.Entities.Exceptions;
using Clinora.Entities.People;
using Clinora.Entities.Security;

namespace Clinora.Business.Services;

public interface IAuthenticationService
{
    Task<UserSession> SignInAsync(string username, string password, CancellationToken cancellationToken = default);

    /// <summary>Changes the signed-in user's own password after checking the current one.</summary>
    Task ChangePasswordAsync(
        string currentPassword, string newPassword, CancellationToken cancellationToken = default);

    void SignOut();
}

internal sealed class AuthenticationService : IAuthenticationService
{
    private const string Rejected = "Kullanıcı adı veya parola hatalı.";

    // Verified for unknown users so that response time does not reveal which usernames exist.
    private static readonly Lazy<string> DecoyHash = new(() => PasswordHasher.Hash(Guid.NewGuid().ToString()));

    private readonly IUnitOfWorkFactory _unitOfWork;
    private readonly UserSessionContext _session;
    private readonly TimeProvider _timeProvider;

    public AuthenticationService(IUnitOfWorkFactory unitOfWork, UserSessionContext session, TimeProvider timeProvider)
    {
        _unitOfWork = unitOfWork;
        _session = session;
        _timeProvider = timeProvider;
    }

    public async Task<UserSession> SignInAsync(
        string username, string password, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrEmpty(password))
        {
            throw new DomainException("Kullanıcı adı ve parola zorunludur.");
        }

        // Invariant casing: tr-TR would turn "ADMIN" into "admın".
        var normalized = username.Trim().ToLowerInvariant();

        await using var work = await _unitOfWork.CreateAsync(cancellationToken);
        var account = await work.Repository<UserAccount>().FindWithAsync(
            u => u.Username == normalized, cancellationToken, u => u.Doctor, u => u.Staff);

        if (account is null)
        {
            PasswordHasher.Verify(password, DecoyHash.Value);
            throw new DomainException(Rejected);
        }

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        if (account.IsLocked(now))
        {
            throw new DomainException("Çok sayıda hatalı deneme yapıldı. Birkaç dakika sonra tekrar deneyin.");
        }

        if (!PasswordHasher.Verify(password, account.PasswordHash))
        {
            account.RegisterFailedLogin(now);
            await work.CommitAsync(cancellationToken);
            throw new DomainException(Rejected);
        }

        account.RegisterSuccessfulLogin();
        await work.CommitAsync(cancellationToken);

        var displayName = account.Doctor?.DisplayName ?? account.Staff?.FullName ?? account.Username;
        var session = new UserSession(
            account.Id, account.Username, displayName, account.Role, account.DoctorId, account.StaffId);
        _session.SignIn(session);
        return session;
    }

    public async Task ChangePasswordAsync(
        string currentPassword, string newPassword, CancellationToken cancellationToken = default)
    {
        var session = _session.Current ?? throw new AccessDeniedException();
        if (string.IsNullOrEmpty(currentPassword))
        {
            throw new DomainException("Mevcut parolanızı girin.");
        }

        if (!PasswordPolicy.IsAcceptable(newPassword))
        {
            throw new DomainException(PasswordPolicy.Message);
        }

        if (newPassword == currentPassword)
        {
            throw new DomainException("Yeni parola mevcut paroladan farklı olmalıdır.");
        }

        await using var work = await _unitOfWork.CreateAsync(cancellationToken);
        var account = await work.Repository<UserAccount>().RequireAsync(session.UserId, cancellationToken);

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        if (account.IsLocked(now))
        {
            throw new DomainException("Çok sayıda hatalı deneme yapıldı. Birkaç dakika sonra tekrar deneyin.");
        }

        if (!PasswordHasher.Verify(currentPassword, account.PasswordHash))
        {
            // An unattended screen must not allow unlimited guessing.
            account.RegisterFailedLogin(now);
            await work.CommitAsync(cancellationToken);
            throw new DomainException("Mevcut parola hatalı.");
        }

        account.PasswordHash = PasswordHasher.Hash(newPassword);
        account.RegisterSuccessfulLogin();
        await work.CommitAsync(cancellationToken);
    }

    public void SignOut() => _session.SignOut();
}
