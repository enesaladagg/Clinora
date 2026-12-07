using Clinora.DataAccess.Context;
using Clinora.Entities.Enums;
using Clinora.Entities.Scheduling;
using Microsoft.EntityFrameworkCore;

namespace Clinora.DataAccess.Repositories;

public interface IAppointmentRepository : IRepository<Appointment>
{
    /// <summary>Untracked appointments intersecting the range, with patient and doctor.</summary>
    Task<IReadOnlyList<Appointment>> GetInRangeAsync(
        DateTime fromUtc,
        DateTime toUtc,
        IReadOnlyCollection<Guid>? doctorIds = null,
        CancellationToken cancellationToken = default);

    Task<bool> HasDoctorOverlapAsync(
        Guid doctorId,
        DateTime startUtc,
        DateTime endUtc,
        Guid? excludedAppointmentId = null,
        CancellationToken cancellationToken = default);

    Task<bool> HasPatientOverlapAsync(
        Guid patientId,
        DateTime startUtc,
        DateTime endUtc,
        Guid? excludedAppointmentId = null,
        CancellationToken cancellationToken = default);
}

internal sealed class AppointmentRepository : EfRepository<Appointment>, IAppointmentRepository
{
    public AppointmentRepository(ClinicDbContext context)
        : base(context)
    {
    }

    public async Task<IReadOnlyList<Appointment>> GetInRangeAsync(
        DateTime fromUtc,
        DateTime toUtc,
        IReadOnlyCollection<Guid>? doctorIds = null,
        CancellationToken cancellationToken = default)
    {
        var query = Set.AsNoTracking()
            .Include(a => a.Patient)
            .Include(a => a.Doctor)
            .Where(a => a.StartAt < toUtc && a.EndAt > fromUtc);

        if (doctorIds is { Count: > 0 })
        {
            query = query.Where(a => doctorIds.Contains(a.DoctorId));
        }

        return await query.OrderBy(a => a.StartAt).ToListAsync(cancellationToken);
    }

    public Task<bool> HasDoctorOverlapAsync(
        Guid doctorId,
        DateTime startUtc,
        DateTime endUtc,
        Guid? excludedAppointmentId = null,
        CancellationToken cancellationToken = default)
        => Overlapping(startUtc, endUtc, excludedAppointmentId)
            .AnyAsync(a => a.DoctorId == doctorId, cancellationToken);

    public Task<bool> HasPatientOverlapAsync(
        Guid patientId,
        DateTime startUtc,
        DateTime endUtc,
        Guid? excludedAppointmentId = null,
        CancellationToken cancellationToken = default)
        => Overlapping(startUtc, endUtc, excludedAppointmentId)
            .AnyAsync(a => a.PatientId == patientId, cancellationToken);

    /// <summary>Mirrors the database exclusion constraints: half open intervals, active rows only.</summary>
    private IQueryable<Appointment> Overlapping(DateTime startUtc, DateTime endUtc, Guid? excludedId)
        => Set.Where(a => a.Id != excludedId
            && a.Status != AppointmentStatus.Cancelled
            && a.Status != AppointmentStatus.NoShow
            && a.StartAt < endUtc
            && a.EndAt > startUtc);
}
