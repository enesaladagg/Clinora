using Clinora.DataAccess.Context;
using Clinora.DataAccess.Seed;
using Microsoft.EntityFrameworkCore;

namespace Clinora.DataAccess;

/// <summary>Brings the database to the current schema and seeds it when empty.</summary>
public interface IDatabaseInitializer
{
    Task InitializeAsync(CancellationToken cancellationToken = default);
}

internal sealed class DatabaseInitializer : IDatabaseInitializer
{
    private readonly IDbContextFactory<ClinicDbContext> _contextFactory;
    private readonly ClinicDataSeeder _seeder;

    public DatabaseInitializer(IDbContextFactory<ClinicDbContext> contextFactory, ClinicDataSeeder seeder)
    {
        _contextFactory = contextFactory;
        _seeder = seeder;
    }

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);
        await context.Database.MigrateAsync(cancellationToken);
        await _seeder.SeedIfEmptyAsync(context, cancellationToken);
    }
}
