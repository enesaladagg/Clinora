using Clinora.DataAccess.Context;
using Clinora.Entities.Clinical;
using Microsoft.EntityFrameworkCore;

namespace Clinora.DataAccess.Repositories;

public interface IClinicalRecordRepository : IRepository<ClinicalRecord>
{
    /// <summary>Returns a tracked record with everything its lifecycle rules need.</summary>
    Task<ClinicalRecord?> GetWithDetailsAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ClinicalRecord>> ListByPatientAsync(
        Guid patientId, CancellationToken cancellationToken = default);
}

internal sealed class ClinicalRecordRepository : EfRepository<ClinicalRecord>, IClinicalRecordRepository
{
    public ClinicalRecordRepository(ClinicDbContext context)
        : base(context)
    {
    }

    public Task<ClinicalRecord?> GetWithDetailsAsync(Guid id, CancellationToken cancellationToken = default)
        => Set.Include(r => r.Patient)
            .Include(r => r.Doctor)
            .Include(r => r.Department)
            .Include(r => r.Prescriptions).ThenInclude(p => p.Items).ThenInclude(i => i.Medication)
            .Include(r => ((MultiSessionTherapyPlan)r).Sessions)
            .AsSplitQuery()
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

    public async Task<IReadOnlyList<ClinicalRecord>> ListByPatientAsync(
        Guid patientId, CancellationToken cancellationToken = default)
        => await Set.AsNoTracking()
            .Include(r => r.Doctor)
            .Include(r => r.Department)
            .Include(r => ((MultiSessionTherapyPlan)r).Sessions)
            .Where(r => r.PatientId == patientId)
            .OrderByDescending(r => r.CreatedAt)
            .AsSplitQuery()
            .ToListAsync(cancellationToken);
}
