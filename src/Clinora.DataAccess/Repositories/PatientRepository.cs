using Clinora.DataAccess.Context;
using Clinora.Entities.Common;
using Clinora.Entities.People;
using Microsoft.EntityFrameworkCore;

namespace Clinora.DataAccess.Repositories;

public interface IPatientRepository : IRepository<Patient>
{
    /// <summary>Searches by name, protocol number or national id prefix.</summary>
    Task<IReadOnlyList<Patient>> SearchAsync(
        string? term, int skip, int take, CancellationToken cancellationToken = default);

    /// <summary>Returns a tracked patient with allergies, conditions and current drugs.</summary>
    Task<Patient?> GetWithMedicalProfileAsync(Guid id, CancellationToken cancellationToken = default);

    Task<bool> NationalIdExistsAsync(
        string nationalId, Guid? excludedPatientId = null, CancellationToken cancellationToken = default);
}

internal sealed class PatientRepository : EfRepository<Patient>, IPatientRepository
{
    public PatientRepository(ClinicDbContext context)
        : base(context)
    {
    }

    public async Task<IReadOnlyList<Patient>> SearchAsync(
        string? term, int skip, int take, CancellationToken cancellationToken = default)
    {
        var query = Set.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(term))
        {
            var name = TurkishText.NormalizeForSearch(term);
            var raw = term.Trim();
            query = query.Where(p =>
                p.SearchName.Contains(name) || p.ProtocolNumber.Contains(name) || p.NationalId.StartsWith(raw));
        }

        return await query
            .OrderBy(p => p.LastName)
            .ThenBy(p => p.FirstName)
            .ThenBy(p => p.Id)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);
    }

    public Task<Patient?> GetWithMedicalProfileAsync(Guid id, CancellationToken cancellationToken = default)
        => Set.Include(p => p.Allergies)
            .Include(p => p.ChronicConditions)
            .Include(p => p.Medications).ThenInclude(m => m.Medication)
            .AsSplitQuery()
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

    public Task<bool> NationalIdExistsAsync(
        string nationalId, Guid? excludedPatientId = null, CancellationToken cancellationToken = default)
        => Set.AnyAsync(p => p.NationalId == nationalId && p.Id != excludedPatientId, cancellationToken);
}
