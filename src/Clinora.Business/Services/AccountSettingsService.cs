using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using Clinora.Business.Common;
using Clinora.Business.Security;
using Clinora.DataAccess.UnitOfWork;
using Clinora.Entities.Common;
using Clinora.Entities.Enums;
using Clinora.Entities.Exceptions;
using Clinora.Entities.People;
using Clinora.Entities.Security;

namespace Clinora.Business.Services;

/// <summary>What a signed-in user sees about themselves. Name and role are changed by the administrator.</summary>
public sealed record MyProfile(
    string FullName, string Username, UserRole Role, string Position, string? Phone, string? Email, bool HasPerson);

/// <summary>The contact details a user may change without the administrator.</summary>
public sealed class ContactModel
{
    public string? Phone { get; set; }

    public string? Email { get; set; }
}

public interface IAccountSettingsService
{
    Task<MyProfile> GetProfileAsync(CancellationToken cancellationToken = default);

    /// <summary>Changes the phone and e-mail of the signed-in user's own staff or doctor record.</summary>
    Task SaveContactAsync(ContactModel model, CancellationToken cancellationToken = default);
}

internal sealed partial class AccountSettingsService : IAccountSettingsService
{
    private readonly IUnitOfWorkFactory _unitOfWork;
    private readonly IUserSessionContext _session;

    public AccountSettingsService(IUnitOfWorkFactory unitOfWork, IUserSessionContext session)
    {
        _unitOfWork = unitOfWork;
        _session = session;
    }

    public async Task<MyProfile> GetProfileAsync(CancellationToken cancellationToken = default)
    {
        var session = _session.Demand(Permission.ManageOwnAccount);
        await using var work = await _unitOfWork.CreateAsync(cancellationToken);
        var person = await FindPersonAsync(work, session, cancellationToken);
        var position = person switch
        {
            Doctor { Department: { } department } => department.Name,
            { } other => other.RoleTitle,
            _ => Captions(session.Role),
        };

        return new MyProfile(
            // Staff display names carry the job title; the profile shows it on its own line.
            person is Doctor ? person.DisplayName : person?.FullName ?? session.DisplayName,
            session.Username,
            session.Role,
            position,
            person?.Phone,
            person?.Email,
            person is not null);
    }

    public async Task SaveContactAsync(ContactModel model, CancellationToken cancellationToken = default)
    {
        var session = _session.Demand(Permission.ManageOwnAccount);
        var phone = PersonMapping.Blank(model.Phone);
        var email = PersonMapping.Blank(model.Email);
        if (phone is not null && !PhonePattern().IsMatch(phone))
        {
            throw new DomainException("Telefon numarası geçerli değil.");
        }

        if (email is not null && (email.Length > 120 || !new EmailAddressAttribute().IsValid(email)))
        {
            throw new DomainException("E-posta adresi geçerli değil.");
        }

        await using var work = await _unitOfWork.CreateAsync(cancellationToken);
        var person = await FindPersonAsync(work, session, cancellationToken)
            ?? throw new DomainException("Bu hesaba bağlı bir kişi kaydı yok; iletişim bilgisi tutulamaz.");
        person.Phone = phone;
        person.Email = email;
        await work.CommitAsync(cancellationToken);
    }

    private static async Task<Person?> FindPersonAsync(
        IUnitOfWork work, UserSession session, CancellationToken cancellationToken)
    {
        if (session.DoctorId is { } doctorId)
        {
            return await work.Repository<Doctor>()
                .FindWithAsync(d => d.Id == doctorId, cancellationToken, d => d.Department);
        }

        return session.StaffId is { } staffId
            ? await work.Repository<ClinicStaff>().FindWithAsync(s => s.Id == staffId, cancellationToken)
            : null;
    }

    private static string Captions(UserRole role) => role switch
    {
        UserRole.Admin => "Yönetici",
        UserRole.Doctor => "Hekim",
        _ => "Hasta Kabul",
    };

    [GeneratedRegex(@"^[0-9 +()-]{7,20}$")]
    private static partial Regex PhonePattern();
}
