using Clinora.DataAccess.Context;
using Clinora.DataAccess.Seed;
using Clinora.Entities.Enums;
using Microsoft.EntityFrameworkCore;

namespace Clinora.DataAccess;

/// <summary>Brings the database to the current schema and seeds it when empty.</summary>
public interface IDatabaseInitializer
{
    Task InitializeAsync(IProgress<StartupStage>? progress = null, CancellationToken cancellationToken = default);

    /// <summary>True when the database answers right now.</summary>
    Task<bool> IsAvailableAsync(CancellationToken cancellationToken = default);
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

    public async Task InitializeAsync(
        IProgress<StartupStage>? progress = null, CancellationToken cancellationToken = default)
    {
        progress?.Report(StartupStage.Connecting);
        await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);
        var pending = await context.Database.GetPendingMigrationsAsync(cancellationToken);
        if (pending.Any())
        {
            progress?.Report(StartupStage.Migrating);
        }

        await context.Database.MigrateAsync(cancellationToken);
        progress?.Report(StartupStage.Seeding);
        await _seeder.SeedIfEmptyAsync(context, cancellationToken);
    }

    public async Task<bool> IsAvailableAsync(CancellationToken cancellationToken = default)
    {
        await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);
        return await context.Database.CanConnectAsync(cancellationToken);
    }
}
