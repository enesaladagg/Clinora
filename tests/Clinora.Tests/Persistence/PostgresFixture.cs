using Clinora.DataAccess;
using Clinora.DataAccess.Context;
using Clinora.DataAccess.UnitOfWork;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Clinora.Tests.Persistence;

/// <summary>
/// Creates a throw-away database on the local PostgreSQL server, migrates and seeds it, and drops it
/// afterwards. Requires <c>docker compose up -d postgres</c>.
/// </summary>
public sealed class PostgresFixture : IAsyncLifetime
{
    private readonly string _databaseName = $"clinora_test_{Guid.NewGuid():N}";
    private ServiceProvider? _services;

    /// <summary>Clock used by migration and seeding; the system clock when null.</summary>
    public TimeProvider? Clock { get; init; }

    private static string ServerConnectionString =>
        Environment.GetEnvironmentVariable("CLINORA_TEST_SERVER")
        ?? "Host=127.0.0.1;Port=5432;Username=clinora;Password=clinora_local_dev";

    public IServiceProvider Services => _services ?? throw new InvalidOperationException("Fixture not initialized.");

    public IUnitOfWorkFactory UnitOfWork => Services.GetRequiredService<IUnitOfWorkFactory>();

    public string ConnectionString => new NpgsqlConnectionStringBuilder(ServerConnectionString)
    {
        Database = _databaseName,
    }.ConnectionString;

    public Task<ClinicDbContext> CreateContextAsync(CancellationToken cancellationToken)
        => Services.GetRequiredService<IDbContextFactory<ClinicDbContext>>().CreateDbContextAsync(cancellationToken);

    public async ValueTask InitializeAsync()
    {
        await ExecuteOnServerAsync($"CREATE DATABASE {_databaseName}");

        var services = new ServiceCollection();
        if (Clock is not null)
        {
            services.AddSingleton(Clock);
        }

        _services = services
            .AddClinicDataAccess(ConnectionString)
            .BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });

        await Services.GetRequiredService<IDatabaseInitializer>().InitializeAsync();
    }

    public async ValueTask DisposeAsync()
    {
        if (_services is not null)
        {
            await _services.DisposeAsync();
        }

        NpgsqlConnection.ClearAllPools();
        await ExecuteOnServerAsync($"DROP DATABASE IF EXISTS {_databaseName} WITH (FORCE)");
    }

    private static async Task ExecuteOnServerAsync(string sql)
    {
        var builder = new NpgsqlConnectionStringBuilder(ServerConnectionString) { Database = "postgres" };
        await using var connection = new NpgsqlConnection(builder.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }
}
