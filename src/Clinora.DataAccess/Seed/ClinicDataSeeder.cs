using Clinora.DataAccess.Context;
using Clinora.Entities.Common;
using Clinora.Entities.Exceptions;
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

    private readonly SeedOptions _options;

    public ClinicDataSeeder(TimeProvider timeProvider, SeedOptions options)
    {
        _timeProvider = timeProvider;
        _options = options;
    }

    public async Task SeedIfEmptyAsync(ClinicDbContext context, CancellationToken cancellationToken)
    {
        // Soft deleted rows count too: a deliberately emptied database is not seeded again.
        if (await context.Departments.IgnoreQueryFilters().AnyAsync(cancellationToken))
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(_options.DemoPassword))
        {
            throw new DomainException(
                "Boş veritabanına demo hesapları açılamadı: yerel ayarlarda 'Seed:DemoPassword' tanımlı değil. " +
                "Proje klasöründeki Kurulum.ps1 betiğini çalıştırın.");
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
        context.AddRange(SeedPeople.CreateUserAccounts(doctors, staff, _options.DemoPassword));
        context.AddRange(patients);

        new SeedActivityGenerator(
            context, departments, doctors, patients, medications, random,
            _timeProvider.GetUtcNow().UtcDateTime, ClinicTime.Today(_timeProvider)).Generate();

        // A single SaveChanges is one transaction: the seed is all or nothing.
        await context.SaveChangesAsync(cancellationToken);
    }
}
