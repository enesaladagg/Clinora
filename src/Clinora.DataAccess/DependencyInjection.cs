using Clinora.DataAccess.Context;
using Clinora.DataAccess.Interceptors;
using Clinora.DataAccess.Seed;
using Clinora.DataAccess.UnitOfWork;
using Clinora.Entities.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Clinora.DataAccess;

public static class DependencyInjection
{
    /// <summary>Registers persistence. Register an <see cref="ICurrentUser"/> first to override the anonymous one.</summary>
    public static IServiceCollection AddClinicDataAccess(
        this IServiceCollection services, string connectionString, string? demoPassword = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton<ICurrentUser, AnonymousCurrentUser>();
        services.AddSingleton<AuditAndSoftDeleteInterceptor>();

        services.AddDbContextFactory<ClinicDbContext>((provider, options) => options
            .UseNpgsql(connectionString)
            .AddInterceptors(provider.GetRequiredService<AuditAndSoftDeleteInterceptor>()));

        services.AddSingleton<IUnitOfWorkFactory, EfUnitOfWorkFactory>();
        services.AddSingleton(new SeedOptions(demoPassword));
        services.AddSingleton<ClinicDataSeeder>();
        services.AddSingleton<IDatabaseInitializer, DatabaseInitializer>();
        return services;
    }

    private sealed class AnonymousCurrentUser : ICurrentUser
    {
        public Guid? UserId => null;
    }
}
