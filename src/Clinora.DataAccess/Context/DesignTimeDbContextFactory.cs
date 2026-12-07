using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Clinora.DataAccess.Context;

/// <summary>Used only by the <c>dotnet ef</c> tooling.</summary>
public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<ClinicDbContext>
{
    public ClinicDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("CLINORA_CONNECTION")
            ?? "Host=127.0.0.1;Port=5432;Database=clinora;Username=clinora;Password=clinora_local_dev";

        var options = new DbContextOptionsBuilder<ClinicDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        return new ClinicDbContext(options);
    }
}
