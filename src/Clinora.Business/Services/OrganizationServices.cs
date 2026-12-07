using Clinora.Business.Common;
using Clinora.Business.Dtos;
using Clinora.Business.Security;
using Clinora.DataAccess.UnitOfWork;
using Clinora.Entities.Common;
using Clinora.Entities.Exceptions;
using Clinora.Entities.Organization;
using Clinora.Entities.People;
using FluentValidation;

namespace Clinora.Business.Services;

public interface IDepartmentService
{
    Task<IReadOnlyList<DepartmentDto>> ListAsync(CancellationToken cancellationToken = default);

    Task<Guid> SaveAsync(DepartmentEditModel model, CancellationToken cancellationToken = default);

    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface IDoctorService
{
    Task<IReadOnlyList<DoctorDto>> ListAsync(CancellationToken cancellationToken = default);

    Task<DoctorEditModel> GetAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Guid> SaveAsync(DoctorEditModel model, CancellationToken cancellationToken = default);

    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Removes the login account, for example when a doctor with medical history leaves.</summary>
    Task RevokeAccountAsync(Guid doctorId, CancellationToken cancellationToken = default);
}

public interface IStaffService
{
    Task<IReadOnlyList<StaffDto>> ListAsync(CancellationToken cancellationToken = default);

    Task<StaffEditModel> GetAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Guid> SaveAsync(StaffEditModel model, CancellationToken cancellationToken = default);

    /// <summary>Soft deletes the staff member together with the login account.</summary>
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

internal static class PersonMapping
{
    public static void Apply(PersonEditModel model, Person person)
    {
        person.FirstName = model.FirstName;
        person.LastName = model.LastName;
        person.NationalId = model.NationalId;
        person.BirthDate = model.BirthDate;
        person.Gender = model.Gender;
        person.Phone = Blank(model.Phone);
        person.Email = Blank(model.Email);
    }

    public static void Fill(Person person, PersonEditModel model)
    {
        model.Id = person.Id;
        model.FirstName = person.FirstName;
        model.LastName = person.LastName;
        model.NationalId = person.NationalId;
        model.BirthDate = person.BirthDate;
        model.Gender = person.Gender;
        model.Phone = person.Phone;
        model.Email = person.Email;
        model.Version = person.Version;
    }

    public static string? Blank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

internal sealed class DepartmentService : IDepartmentService
{
    private readonly IUnitOfWorkFactory _unitOfWork;
    private readonly IUserSessionContext _session;
    private readonly IValidator<DepartmentEditModel> _validator;

    public DepartmentService(
        IUnitOfWorkFactory unitOfWork, IUserSessionContext session, IValidator<DepartmentEditModel> validator)
    {
        _unitOfWork = unitOfWork;
        _session = session;
        _validator = validator;
    }

    public async Task<IReadOnlyList<DepartmentDto>> ListAsync(CancellationToken cancellationToken = default)
    {
        _session.Demand(Permission.ViewPatients);
        await using var work = await _unitOfWork.CreateAsync(cancellationToken);
        var departments = await work.Repository<Department>()
            .ListWithAsync(null, cancellationToken, d => d.Doctors);

        return departments
            .OrderBy(d => d.Name, StringComparer.Create(TurkishText.Culture, ignoreCase: true))
            .Select(d => new DepartmentDto(
                d.Id, d.Code, d.Name, d.SupportsMultiSession, d.DefaultAppointmentMinutes, d.ColorArgb,
                d.Doctors.Count, d.Version))
            .ToList();
    }

    public async Task<Guid> SaveAsync(DepartmentEditModel model, CancellationToken cancellationToken = default)
    {
        _session.Demand(Permission.ManageOrganization);
        await _validator.ValidateAndThrowAsync(model, cancellationToken);

        await using var work = await _unitOfWork.CreateAsync(cancellationToken);
        var repository = work.Repository<Department>();
        Department department;
        if (model.Id is { } id)
        {
            department = await repository.RequireAsync(id, cancellationToken);
            repository.SetExpectedVersion(department, model.Version);
        }
        else
        {
            department = new Department();
            repository.Add(department);
        }

        department.Code = model.Code.Trim();
        department.Name = model.Name.Trim();
        department.SupportsMultiSession = model.SupportsMultiSession;
        department.DefaultAppointmentMinutes = model.DefaultAppointmentMinutes;
        department.ColorArgb = model.ColorArgb;

        await work.CommitAsync(cancellationToken);
        return department.Id;
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        _session.Demand(Permission.ManageOrganization);
        await using var work = await _unitOfWork.CreateAsync(cancellationToken);
        var department = await work.Repository<Department>().RequireAsync(id, cancellationToken);

        if (await work.Repository<Doctor>().AnyAsync(d => d.DepartmentId == id, cancellationToken)
            || await work.ClinicalRecords.AnyAsync(r => r.DepartmentId == id, cancellationToken))
        {
            throw new DomainException("Doktoru veya tıbbi kaydı olan bölüm silinemez.");
        }

        work.Repository<Department>().Remove(department);
        await work.CommitAsync(cancellationToken);
    }
}

internal sealed class DoctorService : IDoctorService
{
    private readonly IUnitOfWorkFactory _unitOfWork;
    private readonly IUserSessionContext _session;
    private readonly IValidator<DoctorEditModel> _validator;

    public DoctorService(
        IUnitOfWorkFactory unitOfWork, IUserSessionContext session, IValidator<DoctorEditModel> validator)
    {
        _unitOfWork = unitOfWork;
        _session = session;
        _validator = validator;
    }

    public async Task<IReadOnlyList<DoctorDto>> ListAsync(CancellationToken cancellationToken = default)
    {
        _session.Demand(Permission.ViewPatients);
        await using var work = await _unitOfWork.CreateAsync(cancellationToken);
        var doctors = await work.Repository<Doctor>().ListWithAsync(null, cancellationToken, d => d.Department);
        var accounts = await work.Repository<UserAccount>().ListAsync(u => u.DoctorId != null, cancellationToken);
        var withAccount = accounts.Select(u => u.DoctorId!.Value).ToHashSet();

        return doctors
            .OrderBy(d => d.FullName, StringComparer.Create(TurkishText.Culture, ignoreCase: true))
            .Select(d => new DoctorDto(
                d.Id, d.DisplayName, d.FullName, d.DepartmentId, d.Department?.Name ?? string.Empty, d.Title,
                d.Phone, withAccount.Contains(d.Id)))
            .ToList();
    }

    public async Task<DoctorEditModel> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        _session.Demand(Permission.ManageOrganization);
        await using var work = await _unitOfWork.CreateAsync(cancellationToken);
        var doctor = await work.Repository<Doctor>()
            .FindWithAsync(d => d.Id == id, cancellationToken, d => d.WorkingHours)
            ?? throw new EntityNotFoundException();

        var model = new DoctorEditModel
        {
            DepartmentId = doctor.DepartmentId,
            Title = doctor.Title,
            DiplomaNumber = doctor.DiplomaNumber,
            WorkingHours = doctor.WorkingHours
                .OrderBy(h => h.DayOfWeek).ThenBy(h => h.StartTime)
                .Select(h => new WorkingHourModel { DayOfWeek = h.DayOfWeek, StartTime = h.StartTime, EndTime = h.EndTime })
                .ToList(),
        };
        PersonMapping.Fill(doctor, model);
        return model;
    }

    public async Task<Guid> SaveAsync(DoctorEditModel model, CancellationToken cancellationToken = default)
    {
        _session.Demand(Permission.ManageOrganization);
        await _validator.ValidateAndThrowAsync(model, cancellationToken);

        await using var work = await _unitOfWork.CreateAsync(cancellationToken);
        var repository = work.Repository<Doctor>();
        Doctor doctor;
        if (model.Id is { } id)
        {
            doctor = await repository.FindWithAsync(d => d.Id == id, cancellationToken, d => d.WorkingHours)
                ?? throw new EntityNotFoundException();
            repository.SetExpectedVersion(doctor, model.Version);
        }
        else
        {
            doctor = new Doctor();
            repository.Add(doctor);
        }

        PersonMapping.Apply(model, doctor);
        doctor.DepartmentId = model.DepartmentId;
        doctor.Title = model.Title.Trim();
        doctor.DiplomaNumber = model.DiplomaNumber.Trim();
        SyncWorkingHours(work, doctor, model.WorkingHours);

        await work.CommitAsync(cancellationToken);
        return doctor.Id;
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        _session.Demand(Permission.ManageOrganization);
        await using var work = await _unitOfWork.CreateAsync(cancellationToken);
        var doctor = await work.Repository<Doctor>().RequireAsync(id, cancellationToken);

        // Medical records must be retained together with their author.
        if (await work.Appointments.AnyAsync(a => a.DoctorId == id, cancellationToken)
            || await work.ClinicalRecords.AnyAsync(r => r.DoctorId == id, cancellationToken))
        {
            throw new DomainException(
                "Randevusu veya tıbbi kaydı olan hekim silinemez. Çalışma saatlerini kaldırıp hesabını kapatın.");
        }

        var hours = work.Repository<DoctorWorkingHour>();
        foreach (var hour in await hours.ListAsync(h => h.DoctorId == id, cancellationToken))
        {
            hours.Remove(hour);
        }

        await RemoveAccountsAsync(work, id, cancellationToken);
        work.Repository<Doctor>().Remove(doctor);
        await work.CommitAsync(cancellationToken);
    }

    public async Task RevokeAccountAsync(Guid doctorId, CancellationToken cancellationToken = default)
    {
        var session = _session.Demand(Permission.ManageOrganization);
        if (session.DoctorId == doctorId)
        {
            throw new DomainException("Kendi hesabınızı kapatamazsınız.");
        }

        await using var work = await _unitOfWork.CreateAsync(cancellationToken);
        await RemoveAccountsAsync(work, doctorId, cancellationToken);
        await work.CommitAsync(cancellationToken);
    }

    private static async Task RemoveAccountsAsync(IUnitOfWork work, Guid doctorId, CancellationToken cancellationToken)
    {
        var accounts = work.Repository<UserAccount>();
        foreach (var account in await accounts.ListAsync(u => u.DoctorId == doctorId, cancellationToken))
        {
            accounts.Remove(account);
        }
    }

    private static void SyncWorkingHours(IUnitOfWork work, Doctor doctor, List<WorkingHourModel> models)
    {
        var existing = doctor.WorkingHours.ToDictionary(h => (h.DayOfWeek, h.StartTime));
        foreach (var model in models)
        {
            if (existing.Remove((model.DayOfWeek, model.StartTime), out var hour))
            {
                hour.EndTime = model.EndTime;
            }
            else
            {
                doctor.WorkingHours.Add(new DoctorWorkingHour
                {
                    DoctorId = doctor.Id,
                    DayOfWeek = model.DayOfWeek,
                    StartTime = model.StartTime,
                    EndTime = model.EndTime,
                });
            }
        }

        foreach (var removed in existing.Values)
        {
            work.Repository<DoctorWorkingHour>().Remove(removed);
        }
    }
}

internal sealed class StaffService : IStaffService
{
    private readonly IUnitOfWorkFactory _unitOfWork;
    private readonly IUserSessionContext _session;
    private readonly IValidator<StaffEditModel> _validator;

    public StaffService(
        IUnitOfWorkFactory unitOfWork, IUserSessionContext session, IValidator<StaffEditModel> validator)
    {
        _unitOfWork = unitOfWork;
        _session = session;
        _validator = validator;
    }

    public async Task<IReadOnlyList<StaffDto>> ListAsync(CancellationToken cancellationToken = default)
    {
        _session.Demand(Permission.ManageOrganization);
        await using var work = await _unitOfWork.CreateAsync(cancellationToken);
        var staff = await work.Repository<ClinicStaff>().ListAsync(cancellationToken: cancellationToken);
        var accounts = await work.Repository<UserAccount>().ListAsync(u => u.StaffId != null, cancellationToken);
        var withAccount = accounts.Select(u => u.StaffId!.Value).ToHashSet();

        return staff
            .OrderBy(s => s.FullName, StringComparer.Create(TurkishText.Culture, ignoreCase: true))
            .Select(s => new StaffDto(s.Id, s.FullName, s.RoleTitle, s.Phone, withAccount.Contains(s.Id)))
            .ToList();
    }

    public async Task<StaffEditModel> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        _session.Demand(Permission.ManageOrganization);
        await using var work = await _unitOfWork.CreateAsync(cancellationToken);
        var staff = await work.Repository<ClinicStaff>().RequireAsync(id, cancellationToken);
        var model = new StaffEditModel { Position = staff.Position, HireDate = staff.HireDate };
        PersonMapping.Fill(staff, model);
        return model;
    }

    public async Task<Guid> SaveAsync(StaffEditModel model, CancellationToken cancellationToken = default)
    {
        _session.Demand(Permission.ManageOrganization);
        await _validator.ValidateAndThrowAsync(model, cancellationToken);

        await using var work = await _unitOfWork.CreateAsync(cancellationToken);
        var repository = work.Repository<ClinicStaff>();
        ClinicStaff staff;
        if (model.Id is { } id)
        {
            staff = await repository.RequireAsync(id, cancellationToken);
            repository.SetExpectedVersion(staff, model.Version);
        }
        else
        {
            staff = new ClinicStaff();
            repository.Add(staff);
        }

        PersonMapping.Apply(model, staff);
        staff.Position = model.Position;
        staff.HireDate = model.HireDate;

        await work.CommitAsync(cancellationToken);
        return staff.Id;
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var session = _session.Demand(Permission.ManageOrganization);
        if (session.StaffId == id)
        {
            throw new DomainException("Kendi kaydınızı silemezsiniz.");
        }

        await using var work = await _unitOfWork.CreateAsync(cancellationToken);
        var staff = await work.Repository<ClinicStaff>().RequireAsync(id, cancellationToken);
        var accounts = work.Repository<UserAccount>();
        foreach (var account in await accounts.ListAsync(u => u.StaffId == id, cancellationToken))
        {
            accounts.Remove(account);
        }

        work.Repository<ClinicStaff>().Remove(staff);
        await work.CommitAsync(cancellationToken);
    }
}
