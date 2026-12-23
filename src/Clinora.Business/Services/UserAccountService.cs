using Clinora.Business.Common;
using Clinora.Business.Security;
using Clinora.DataAccess.UnitOfWork;
using Clinora.Entities.Enums;
using Clinora.Entities.Exceptions;
using Clinora.Entities.People;
using Clinora.Entities.Security;
using FluentValidation;
using FluentValidation.Results;

namespace Clinora.Business.Services;

/// <summary>The person a login account belongs to; exactly one of the ids is set.</summary>
public sealed record AccountOwner(Guid? DoctorId, Guid? StaffId);

public sealed class AccountEditModel
{
    public Guid? DoctorId { get; set; }

    public Guid? StaffId { get; set; }

    public string Username { get; set; } = string.Empty;

    /// <summary>New password. Empty keeps the password of an existing account; a new account needs one.</summary>
    public string Password { get; set; } = string.Empty;

    public UserRole Role { get; set; }
}

public sealed record AccountDto(string Username, UserRole Role);

public interface IUserAccountService
{
    /// <summary>The account of a doctor or staff member, or null when there is none.</summary>
    Task<AccountDto?> GetAsync(AccountOwner owner, CancellationToken cancellationToken = default);

    /// <summary>Opens an account, or changes the username, role and (when given) the password of the existing one.</summary>
    Task SaveAsync(AccountEditModel model, CancellationToken cancellationToken = default);

    Task RevokeAsync(AccountOwner owner, CancellationToken cancellationToken = default);
}

/// <summary>One password rule for accounts opened by the administrator and for self-service changes.</summary>
internal static class PasswordPolicy
{
    public const string Message = "Parola en az 8 karakter olmalı, en az bir harf ve bir rakam içermelidir.";

    public static bool IsAcceptable(string password)
        => password.Length is >= 8 and <= 100 && password.Any(char.IsLetter) && password.Any(char.IsDigit);
}

internal sealed class AccountValidator : AbstractValidator<AccountEditModel>
{
    public AccountValidator()
    {
        RuleFor(m => m)
            .Must(m => (m.DoctorId is null) != (m.StaffId is null))
            .WithMessage("Hesap bir hekime veya bir personele ait olmalıdır.");
        RuleFor(m => m.Username)
            .Matches("^[a-z0-9._-]{3,40}$")
            .WithMessage("Kullanıcı adı 3-40 karakter olmalı; küçük İngilizce harf, rakam, nokta, tire içerebilir.");
        RuleFor(m => m.Password)
            .Must(PasswordPolicy.IsAcceptable)
            .WithMessage(PasswordPolicy.Message)
            .When(m => m.Password.Length > 0);
        RuleFor(m => m.Role)
            .Must((model, role) => model.DoctorId is not null
                ? role == UserRole.Doctor
                : role is UserRole.Admin or UserRole.Receptionist)
            .WithMessage("Hekim hesabı hekim rolünde; personel hesabı yönetici veya hasta kabul rolünde olmalıdır.");
    }
}

internal sealed class UserAccountService : IUserAccountService
{
    private readonly IUnitOfWorkFactory _unitOfWork;
    private readonly IUserSessionContext _session;
    private readonly IValidator<AccountEditModel> _validator;

    public UserAccountService(
        IUnitOfWorkFactory unitOfWork, IUserSessionContext session, IValidator<AccountEditModel> validator)
    {
        _unitOfWork = unitOfWork;
        _session = session;
        _validator = validator;
    }

    public async Task<AccountDto?> GetAsync(AccountOwner owner, CancellationToken cancellationToken = default)
    {
        _session.Demand(Permission.ManageOrganization);
        await using var work = await _unitOfWork.CreateAsync(cancellationToken);
        var account = await FindAsync(work, owner, cancellationToken);
        return account is null ? null : new AccountDto(account.Username, account.Role);
    }

    public async Task SaveAsync(AccountEditModel model, CancellationToken cancellationToken = default)
    {
        var session = _session.Demand(Permission.ManageOrganization);

        // Invariant casing: tr-TR would turn "I" into a dotless letter.
        model.Username = model.Username.Trim().ToLowerInvariant();
        await _validator.ValidateAndThrowAsync(model, cancellationToken);

        await using var work = await _unitOfWork.CreateAsync(cancellationToken);
        var accounts = work.Repository<UserAccount>();
        var owner = new AccountOwner(model.DoctorId, model.StaffId);

        if (model.DoctorId is { } doctorId)
        {
            await work.Repository<Doctor>().RequireAsync(doctorId, cancellationToken);
        }
        else
        {
            await work.Repository<ClinicStaff>().RequireAsync(model.StaffId!.Value, cancellationToken);
        }

        var account = await FindAsync(work, owner, cancellationToken);
        if (await accounts.AnyAsync(
                u => u.Username == model.Username && (account == null || u.Id != account.Id), cancellationToken))
        {
            throw new DomainException("Bu kullanıcı adı başka bir hesapta kullanılıyor.");
        }

        if (account is null)
        {
            if (model.Password.Length == 0)
            {
                throw new ValidationException([new ValidationFailure(nameof(model.Password), "Yeni hesap için parola girin.")]);
            }

            account = new UserAccount { DoctorId = model.DoctorId, StaffId = model.StaffId };
            accounts.Add(account);
        }
        else if (account.Id == session.UserId && account.Role != model.Role)
        {
            throw new DomainException("Kendi rolünüzü değiştiremezsiniz.");
        }

        account.Username = model.Username;
        account.Role = model.Role;
        if (model.Password.Length > 0)
        {
            account.PasswordHash = PasswordHasher.Hash(model.Password);
            account.RegisterSuccessfulLogin(); // A new password also lifts a lockout.
        }

        await work.CommitAsync(cancellationToken);
    }

    public async Task RevokeAsync(AccountOwner owner, CancellationToken cancellationToken = default)
    {
        var session = _session.Demand(Permission.ManageOrganization);
        await using var work = await _unitOfWork.CreateAsync(cancellationToken);
        var account = await FindAsync(work, owner, cancellationToken)
            ?? throw new EntityNotFoundException("Kapatılacak bir giriş hesabı yok.");
        if (account.Id == session.UserId)
        {
            throw new DomainException("Kendi hesabınızı kapatamazsınız.");
        }

        work.Repository<UserAccount>().Remove(account);
        await work.CommitAsync(cancellationToken);
    }

    private static Task<UserAccount?> FindAsync(
        IUnitOfWork work, AccountOwner owner, CancellationToken cancellationToken)
        => owner.DoctorId is { } doctorId
            ? work.Repository<UserAccount>().FindWithAsync(u => u.DoctorId == doctorId, cancellationToken)
            : work.Repository<UserAccount>().FindWithAsync(u => u.StaffId == owner.StaffId, cancellationToken);
}
