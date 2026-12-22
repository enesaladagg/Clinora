using Clinora.Business;
using Clinora.UI.Common;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Clinora.UI.Bootstrap;

/// <summary>Composition root of the desktop application.</summary>
public static class AppHost
{
    /// <summary>The connection string lives in an untracked file, so a fresh clone has none yet.</summary>
    public static bool HasLocalSettings()
        => !string.IsNullOrWhiteSpace(
            BuildConfiguration().GetConnectionString(Business.DependencyInjection.ConnectionStringName));

    private static IConfigurationRoot BuildConfiguration() => new ConfigurationBuilder()
        .SetBasePath(AppContext.BaseDirectory)
        .AddJsonFile("appsettings.json", optional: false)
        .AddJsonFile("appsettings.Local.json", optional: true)
        .AddEnvironmentVariables()
        .Build();

    public static ServiceProvider BuildServices()
    {
        var configuration = BuildConfiguration();

        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddLogging(logging => logging
            .SetMinimumLevel(LogLevel.Warning)
            .AddProvider(new FileLoggerProvider()));
        services.AddClinicBusiness(configuration);
        services.AddSingleton<ExceptionPresenter>();
        services.AddSingleton<UserPreferences>();
        services.AddSingleton<IDialogFactory, DialogFactory>();

        return services.BuildServiceProvider(
            new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
    }
}
