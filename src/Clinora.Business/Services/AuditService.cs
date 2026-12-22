using Clinora.Business.Common;
using Clinora.Business.Security;
using Clinora.DataAccess.UnitOfWork;
using Clinora.Entities.Clinical;
using Clinora.Entities.Common;
using Clinora.Entities.Enums;
using Clinora.Entities.Organization;
using Clinora.Entities.People;
using Clinora.Entities.Scheduling;
using Clinora.Entities.Security;

namespace Clinora.Business.Services;

public sealed record AuditRow(
    DateTime At, string UserName, AuditAction Action, string Subject, Guid? SubjectId, string? SubjectName, string? Detail);

public interface IAuditService
{
    /// <summary>The activity log of a date range, newest first.</summary>
    Task<IReadOnlyList<AuditRow>> ListAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken = default);
}

internal sealed class AuditService : IAuditService
{
    // Reopening the same record while working on it is one visit, not many.
    private static readonly TimeSpan SameVisit = TimeSpan.FromMinutes(10);

    private readonly IUnitOfWorkFactory _unitOfWork;
    private readonly IUserSessionContext _session;
    private readonly TimeProvider _timeProvider;

    public AuditService(IUnitOfWorkFactory unitOfWork, IUserSessionContext session, TimeProvider timeProvider)
    {
        _unitOfWork = unitOfWork;
        _session = session;
        _timeProvider = timeProvider;
    }

    public async Task<IReadOnlyList<AuditRow>> ListAsync(
        DateOnly from, DateOnly to, CancellationToken cancellationToken = default)
    {
        _session.Demand(Permission.ViewAuditLog);
        var start = ClinicTime.ToUtc(from, TimeOnly.MinValue);
        var end = ClinicTime.ToUtc(to.AddDays(1), TimeOnly.MinValue);
        await using var work = await _unitOfWork.CreateAsync(cancellationToken);
        var lines = await work.Repository<AuditEntry>()
            .ListAsync(a => a.CreatedAt >= start && a.CreatedAt < end, cancellationToken);
        var names = (await work.Repository<UserAccount>().ListWithAsync(null, cancellationToken, u => u.Doctor, u => u.Staff))
            .ToDictionary(u => u.Id, u => u.Doctor?.DisplayName ?? u.Staff?.FullName ?? u.Username);

        var subjects = await SubjectNamesAsync(work, lines, cancellationToken);

        return lines
            .OrderByDescending(a => a.CreatedAt)
            .Select(a => new AuditRow(
                a.CreatedAt,
                a.CreatedBy is { } user ? names.GetValueOrDefault(user, "Kapatılmış hesap") : "—",
                a.Action, a.Subject, a.SubjectId,
                a.SubjectId is { } id ? subjects.GetValueOrDefault(id) : null, a.Detail))
            .ToList();
    }

    /// <summary>Whose record a line is about. Records that were deleted meanwhile have no name.</summary>
    private static async Task<Dictionary<Guid, string>> SubjectNamesAsync(
        IUnitOfWork work, IEnumerable<AuditEntry> lines, CancellationToken cancellationToken)
    {
        var ids = lines.Where(l => l.SubjectId is not null).Select(l => l.SubjectId!.Value).Distinct().ToList();
        var names = new Dictionary<Guid, string>();
        foreach (var patient in await work.Repository<Patient>().ListAsync(p => ids.Contains(p.Id), cancellationToken))
        {
            names[patient.Id] = patient.DisplayName;
        }

        foreach (var record in await work.Repository<ClinicalRecord>()
                     .ListWithAsync(r => ids.Contains(r.Id), cancellationToken, r => r.Patient))
        {
            names[record.Id] = record.Patient?.DisplayName ?? string.Empty;
        }

        foreach (var appointment in await work.Repository<Appointment>()
                     .ListWithAsync(a => ids.Contains(a.Id), cancellationToken, a => a.Patient))
        {
            names[appointment.Id] = appointment.Patient?.DisplayName ?? string.Empty;
        }

        foreach (var account in await work.Repository<UserAccount>().ListAsync(u => ids.Contains(u.Id), cancellationToken))
        {
            names[account.Id] = account.Username;
        }

        foreach (var doctor in await work.Repository<Doctor>().ListAsync(d => ids.Contains(d.Id), cancellationToken))
        {
            names[doctor.Id] = doctor.DisplayName;
        }

        foreach (var staff in await work.Repository<ClinicStaff>().ListAsync(s => ids.Contains(s.Id), cancellationToken))
        {
            names[staff.Id] = staff.DisplayName;
        }

        foreach (var department in await work.Repository<Department>().ListAsync(d => ids.Contains(d.Id), cancellationToken))
        {
            names[department.Id] = department.Name;
        }

        return names;
    }

    /// <summary>Notes that somebody looked at a patient or a clinical record.</summary>
    public async Task ViewedAsync(string subject, Guid id, CancellationToken cancellationToken)
    {
        if (_session.Current is not { } session)
        {
            return;
        }

        await using var work = await _unitOfWork.CreateAsync(cancellationToken);
        var since = _timeProvider.GetUtcNow().UtcDateTime - SameVisit;
        var repository = work.Repository<AuditEntry>();
        if (await repository.AnyAsync(
                a => a.Action == AuditAction.Viewed && a.SubjectId == id && a.CreatedBy == session.UserId && a.CreatedAt >= since,
                cancellationToken))
        {
            return;
        }

        repository.Add(new AuditEntry(AuditAction.Viewed, subject, id));
        await work.CommitAsync(cancellationToken);
    }
}
