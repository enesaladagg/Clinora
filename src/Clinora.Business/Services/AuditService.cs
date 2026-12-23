using System.Linq.Expressions;
using Clinora.Business.Common;
using Clinora.Business.Security;
using Clinora.DataAccess.UnitOfWork;
using Clinora.Entities.Clinical;
using Clinora.Entities.Common;
using Clinora.Entities.Enums;
using Clinora.Entities.Medical;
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
        await AddAsync<Patient>(p => p.DisplayName);
        await AddAsync<PatientAllergy>(a => a.Patient?.DisplayName, a => a.Patient);
        await AddAsync<PatientChronicCondition>(c => c.Patient?.DisplayName, c => c.Patient);
        await AddAsync<PatientMedication>(m => m.Patient?.DisplayName, m => m.Patient);
        await AddAsync<Appointment>(a => a.Patient?.DisplayName, a => a.Patient);
        await AddAsync<ClinicalRecord>(r => r.Patient?.DisplayName, r => r.Patient);
        await AddAsync<TreatmentSession>(s => s.Plan?.Patient?.DisplayName, s => s.Plan!.Patient);
        await AddAsync<Prescription>(p => p.Treatment?.Patient?.DisplayName, p => p.Treatment!.Patient);
        await AddAsync<PrescriptionItem>(i => i.Prescription?.Treatment?.Patient?.DisplayName, i => i.Prescription!.Treatment!.Patient);
        await AddAsync<LabOrder>(o => o.Treatment?.Patient?.DisplayName, o => o.Treatment!.Patient);
        await AddAsync<LabResult>(r => r.LabOrder?.Treatment?.Patient?.DisplayName, r => r.LabOrder!.Treatment!.Patient);
        await AddAsync<ImagingOrder>(o => o.Treatment?.Patient?.DisplayName, o => o.Treatment!.Patient);
        // Pictures stay without a name: finding it would read them all from the database. Their order is logged with them.
        await AddAsync<AiAnalysisReport>(r => r.Patient?.DisplayName, r => r.Patient);
        await AddAsync<UserAccount>(u => u.Username);
        await AddAsync<Doctor>(d => d.DisplayName);
        await AddAsync<DoctorWorkingHour>(h => h.Doctor?.DisplayName, h => h.Doctor);
        await AddAsync<ClinicStaff>(s => s.DisplayName);
        await AddAsync<Department>(d => d.Name);
        return names;

        async Task AddAsync<T>(Func<T, string?> nameOf, params Expression<Func<T, object?>>[] includes)
            where T : BaseEntity
        {
            foreach (var entity in await work.Repository<T>().ListWithAsync(e => ids.Contains(e.Id), cancellationToken, includes))
            {
                names[entity.Id] = nameOf(entity) ?? string.Empty;
            }
        }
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
