using Clinora.Entities.Enums;
using Clinora.Business.AI;
using Clinora.Business.AI.Pipeline;
using Clinora.Business.AI.Providers;
using Clinora.Business.Dtos;
using Clinora.Business.Scheduling;
using Clinora.Business.Security;
using Clinora.Business.Services;
using Clinora.Business.Validation;
using Clinora.DataAccess;
using Clinora.Entities.Common;
using FluentValidation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Clinora.Business;

/// <summary>Migrates and seeds the database; the only persistence operation the UI may start.</summary>
public interface IDatabaseStartup
{
    Task InitializeAsync(IProgress<StartupStage>? progress = null, CancellationToken cancellationToken = default);

    /// <summary>True when the database answers right now.</summary>
    Task<bool> IsAvailableAsync(CancellationToken cancellationToken = default);
}

public static class DependencyInjection
{
    public const string ConnectionStringName = "ClinicDb";
    public const string DemoPasswordKey = "Seed:DemoPassword";

    public static IServiceCollection AddClinicBusiness(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString(ConnectionStringName)
            ?? throw new InvalidOperationException($"Connection string '{ConnectionStringName}' is missing.");

        // Registered before data access so that audit columns record the signed-in user.
        services.AddSingleton<UserSessionContext>();
        services.AddSingleton<IUserSessionContext>(p => p.GetRequiredService<UserSessionContext>());
        services.AddSingleton<ICurrentUser>(p => p.GetRequiredService<UserSessionContext>());
        services.AddClinicDataAccess(connectionString, configuration[DemoPasswordKey]);
        services.AddLogging();
        services.AddSingleton<IDatabaseStartup, DatabaseStartup>();

        AddValidators(services);
        AddServices(services);
        AddAi(services, configuration);
        return services;
    }

    private static void AddValidators(IServiceCollection services)
    {
        services.AddTransient<IValidator<PatientEditModel>, PatientValidator>();
        services.AddTransient<IValidator<DoctorEditModel>, DoctorValidator>();
        services.AddTransient<IValidator<StaffEditModel>, StaffValidator>();
        services.AddTransient<IValidator<DepartmentEditModel>, DepartmentValidator>();
        services.AddTransient<IValidator<AppointmentEditModel>, AppointmentValidator>();
        services.AddTransient<IValidator<ClinicalDataModel>, ClinicalDataValidator>();
        services.AddTransient<IValidator<TherapyPlanModel>, TherapyPlanValidator>();
        services.AddTransient<IValidator<SessionScheduleModel>, SessionScheduleValidator>();
        services.AddTransient<IValidator<PrescriptionRequest>, PrescriptionValidator>();
        services.AddTransient<IValidator<LabOrderRequest>, LabOrderValidator>();
        services.AddTransient<IValidator<ImagingOrderRequest>, ImagingOrderValidator>();
        services.AddTransient<IValidator<ImagingReportModel>, ImagingReportValidator>();
        services.AddTransient<IValidator<LabResultsModel>, LabResultsValidator>();
    }

    private static void AddServices(IServiceCollection services)
    {
        services.AddTransient<AppointmentConflictDetector>();
        services.AddTransient<AuditService>();
        services.AddTransient<IAuditService>(p => p.GetRequiredService<AuditService>());
        services.AddTransient<IAuthenticationService, AuthenticationService>();
        services.AddTransient<IDepartmentService, DepartmentService>();
        services.AddTransient<IDoctorService, DoctorService>();
        services.AddTransient<IStaffService, StaffService>();
        services.AddTransient<IPatientService, PatientService>();
        services.AddTransient<IMedicationService, MedicationService>();
        services.AddTransient<IAppointmentService, AppointmentService>();
        services.AddTransient<ITreatmentService, TreatmentService>();
        services.AddTransient<IPrescriptionService, PrescriptionService>();
        services.AddTransient<ILabService, LabService>();
        services.AddTransient<IImagingService, ImagingService>();
        services.AddTransient<IAiReportService, AiReportService>();
        services.AddTransient<IValidator<AccountEditModel>, AccountValidator>();
        services.AddTransient<IUserAccountService, UserAccountService>();
        services.AddTransient<IAccountSettingsService, AccountSettingsService>();
        services.AddTransient<IDashboardService, DashboardService>();
    }

    private static void AddAi(IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<AiOptions>().Bind(configuration.GetSection(AiOptions.SectionName));
        // Redirects are refused: a custom API key header would follow them to another host.
        services.AddHttpClient<GeminiClinicalProvider>()
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { AllowAutoRedirect = false });
        services.AddHttpClient<GroqClinicalProvider>()
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { AllowAutoRedirect = false });
        services.AddTransient<IClinicalAiProvider>(p => p.GetRequiredService<GeminiClinicalProvider>());
        services.AddTransient<IClinicalAiProvider>(p => p.GetRequiredService<GroqClinicalProvider>());
        services.AddTransient<IClinicalAiProvider, OfflineClinicalFallbackProvider>();
        services.AddSingleton<ProviderHealthTracker>();
        services.AddTransient<AiFallbackChain>();
        services.AddTransient<PatientContextFactory>();
        services.AddTransient<IAIAnalysisService, AiAnalysisService>();
    }

    private sealed class DatabaseStartup(IDatabaseInitializer initializer) : IDatabaseStartup
    {
        public Task InitializeAsync(
            IProgress<StartupStage>? progress = null, CancellationToken cancellationToken = default)
            => initializer.InitializeAsync(progress, cancellationToken);

        public Task<bool> IsAvailableAsync(CancellationToken cancellationToken = default)
            => initializer.IsAvailableAsync(cancellationToken);
    }
}
