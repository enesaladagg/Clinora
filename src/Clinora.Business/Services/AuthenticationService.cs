using Clinora.Business.Common;
using Clinora.Business.Security;
using Clinora.DataAccess.UnitOfWork;
using Clinora.Entities.Enums;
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

    /// <summary>Asks the signed-in user to prove who they are again, for the idle lock.</summary>
    Task ConfirmPasswordAsync(string password, CancellationToken cancellationToken = default);

    void SignOut();
}

internal sealed class AuthenticationService : IAuthenticationService
{
    // The same answer for an unknown name, a wrong password and a locked account: anything more
    // specific would tell a stranger which user names exist.
    private const string Rejected =
        "Kullanıcı adı veya parola hatalı. Art arda 5 hatalı denemeden sonra hesap 5 dakika kilitlenir.";
    private const string LockedOut = "Çok sayıda hatalı deneme yapıldı. 5 dakika sonra tekrar deneyin.";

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

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var usable = account is not null && !account.IsLocked(now);
        // Hashing is slow on purpose; it must not freeze the window. It also runs when the answer is already no.
        var correct = await Task.Run(
            () => PasswordHasher.Verify(password, usable ? account!.PasswordHash : DecoyHash.Value), cancellationToken);
        if (account is null || !usable || !correct)
        {
            if (usable)
            {
                account!.RegisterFailedLogin(now);
            }

            // The typed name is not logged for unknown users: people sometimes type their password there.
            work.Repository<AuditEntry>().Add(new AuditEntry(
                AuditAction.SignInFailed, nameof(UserAccount), account?.Id,
                account is null ? "Bilinmeyen kullanıcı adı" : usable ? "Hatalı parola" : "Hesap kilitli"));
            await work.CommitAsync(cancellationToken);
            throw new DomainException(Rejected);
        }

        account.RegisterSuccessfulLogin();
        if (PasswordHasher.NeedsRehash(account.PasswordHash))
        {
            account.PasswordHash = await Task.Run(() => PasswordHasher.Hash(password), cancellationToken);
        }

        work.Repository<AuditEntry>().Add(
            new AuditEntry(AuditAction.SignedIn, nameof(UserAccount), account.Id) { CreatedBy = account.Id });
        await work.CommitAsync(cancellationToken);

        var displayName = account.Doctor?.DisplayName ?? account.Staff?.FullName ?? account.Username;
        var session = new UserSession(
            account.Id, account.Username, displayName, account.Role, account.DoctorId, account.StaffId);
        _session.SignIn(session);
        return session;
    }

    public async Task ConfirmPasswordAsync(string password, CancellationToken cancellationToken = default)
    {
        var session = _session.Current ?? throw new AccessDeniedException();
        await using var work = await _unitOfWork.CreateAsync(cancellationToken);
        var account = await work.Repository<UserAccount>().RequireAsync(session.UserId, cancellationToken);
        await CheckAsync(work, account, password, cancellationToken);
        account.RegisterSuccessfulLogin();
        await work.CommitAsync(cancellationToken);
    }

    /// <summary>Refuses a wrong password and counts it, so an unattended screen allows no endless guessing.</summary>
    private async Task CheckAsync(
        IUnitOfWork work, UserAccount account, string password, CancellationToken cancellationToken)
    {
        var now = _timeProvider.GetUtcNow().UtcDateTime;
        if (account.IsLocked(now))
        {
            throw new DomainException(LockedOut);
        }

        if (string.IsNullOrEmpty(password)
            || !await Task.Run(() => PasswordHasher.Verify(password, account.PasswordHash), cancellationToken))
        {
            account.RegisterFailedLogin(now);
            await work.CommitAsync(cancellationToken);
            throw new DomainException("Mevcut parola hatalı.");
        }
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
        await CheckAsync(work, account, currentPassword, cancellationToken);

        account.PasswordHash = await Task.Run(() => PasswordHasher.Hash(newPassword), cancellationToken);
        work.Repository<AuditEntry>().Add(new AuditEntry(AuditAction.PasswordChanged, nameof(UserAccount), account.Id));
        account.RegisterSuccessfulLogin();
        await work.CommitAsync(cancellationToken);
    }

    public void SignOut() => _session.SignOut();
}
