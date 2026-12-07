using Clinora.DataAccess.Context;
using Clinora.Entities.Common;
using Clinora.Entities.Medical;
using Clinora.Entities.Organization;
using Clinora.Entities.People;
using Microsoft.EntityFrameworkCore;

namespace Clinora.DataAccess.Seed;

/// <summary>
/// Fills an empty database with fictitious demo data. Dates are relative to the run date so the
/// calendar is populated on the day of a presentation.
/// </summary>
internal sealed class ClinicDataSeeder
{
    private const int RandomSeed = 20261207;

    private readonly TimeProvider _timeProvider;

    public ClinicDataSeeder(TimeProvider timeProvider) => _timeProvider = timeProvider;

    public async Task SeedIfEmptyAsync(ClinicDbContext context, CancellationToken cancellationToken)
    {
        // Soft deleted rows count too: a deliberately emptied database is not seeded again.
        if (await context.Departments.IgnoreQueryFilters().AnyAsync(cancellationToken))
        {
            return;
        }

        var random = new Random(RandomSeed);
        List<Department> departments = SeedCatalog.CreateDepartments();
        List<Medication> medications = SeedCatalog.CreateMedications();
        List<Doctor> doctors = SeedPeople.CreateDoctors(departments);
        List<ClinicStaff> staff = SeedPeople.CreateStaff();
        List<Patient> patients = SeedPeople.CreatePatients(medications, random);

        context.AddRange(departments);
        context.AddRange(medications);
        context.AddRange(doctors);
        context.AddRange(SeedPeople.CreateWorkingHours(doctors));
        context.AddRange(staff);
        context.AddRange(SeedPeople.CreateUserAccounts(doctors, staff));
        context.AddRange(patients);

        new SeedActivityGenerator(
            context, departments, doctors, patients, medications, random,
            _timeProvider.GetUtcNow().UtcDateTime, ClinicTime.Today(_timeProvider)).Generate();

        // A single SaveChanges is one transaction: the seed is all or nothing.
        await context.SaveChangesAsync(cancellationToken);
    }
}
