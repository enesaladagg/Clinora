using System.Data.Common;
using System.Diagnostics;
using System.IO;
using System.Net.Sockets;
using Clinora.Business;
using Clinora.Entities.Enums;
using Clinora.Entities.Exceptions;
using Clinora.UI.Common;
using DevExpress.XtraEditors;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Clinora.UI.Shell;

/// <summary>Migrates and seeds the database while telling which step is running.</summary>
public partial class SplashForm : XtraForm
{
    private readonly IDatabaseStartup _startup;
    private readonly IConfiguration _configuration;
    private readonly ILogger<SplashForm> _logger;

    public SplashForm(IDatabaseStartup startup, IConfiguration configuration, ILogger<SplashForm> logger)
    {
        _startup = startup;
        _configuration = configuration;
        _logger = logger;
        InitializeComponent();
        IconOptions.Icon = Branding.AppIcon;
        view.ShowStep("Tema ve bileşenler hazırlanıyor…", .15F);
        btnRetry.Click += (_, _) => _ = StartAsync();
        btnSettings.Click += (_, _) => OpenSettingsFolder();
        btnQuit.Click += (_, _) => DialogResult = DialogResult.Cancel;
        ShowActions(false);
        Opacity = 0;
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        ClinoraTheme.Apply(this);
        WindowFrame.RoundCorners(this);
    }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        await FadeAsync(1);
        await StartAsync();
    }

    private async Task StartAsync()
    {
        ShowActions(false);
        var progress = new Progress<StartupStage>(stage => view.ShowStep(
            stage switch
            {
                StartupStage.Connecting => "Veritabanı bağlantısı doğrulanıyor…",
                StartupStage.Migrating => "Veritabanı güncelleniyor…",
                _ => "Klinik verileri yükleniyor…",
            },
            stage switch { StartupStage.Connecting => .4F, StartupStage.Migrating => .65F, _ => .85F }));
        try
        {
            await _startup.InitializeAsync(progress);
            view.ShowStep("Hazır", 1);
            await FadeAsync(0);
            DialogResult = DialogResult.OK;
        }
        catch (Exception exception)
        {
            LogFailure(_logger, exception);
            var (title, detail) = Explain(exception);
            view.ShowFailure(title, detail);
            ShowActions(true);
        }
    }

    private (string Title, string Detail) Explain(Exception exception)
    {
        if (exception is DomainException)
        {
            return ("Başlangıç ayarı eksik", exception.Message);
        }

        for (var inner = exception; inner is not null; inner = inner.InnerException)
        {
            if (inner is SocketException or TimeoutException)
            {
                return ("Veritabanına ulaşılamıyor", $"{Target()} yanıt vermiyor. Docker Desktop'ın açık olduğunu kontrol edip yeniden deneyin.");
            }
        }

        return ("Veritabanı hazırlanamadı", "Bağlantı ayarlarını kontrol edin. Ayrıntılar günlük dosyasına yazıldı.");
    }

    /// <summary>Host and port only; the user name and password are never shown.</summary>
    private string Target()
    {
        var parts = new DbConnectionStringBuilder
        {
            ConnectionString = _configuration.GetConnectionString(Business.DependencyInjection.ConnectionStringName),
        };
        return parts.TryGetValue("Host", out var host) && parts.TryGetValue("Port", out var port) ? $"{host}:{port}" : "Sunucu";
    }

    private static void OpenSettingsFolder()
    {
        var file = Path.Combine(AppContext.BaseDirectory, "appsettings.Local.json");
        using var explorer = Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{file}\"") { UseShellExecute = true });
    }

    private void ShowActions(bool visible)
    {
        btnRetry.Visible = btnSettings.Visible = btnQuit.Visible = visible;
        if (visible)
        {
            btnRetry.Select();
        }
    }

    private async Task FadeAsync(double target)
    {
        while (!IsDisposed && Math.Abs(Opacity - target) > .01)
        {
            Opacity = target > Opacity ? Math.Min(target, Opacity + .12) : Math.Max(target, Opacity - .16);
            await Task.Delay(15);
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Database startup failed")]
    private static partial void LogFailure(ILogger logger, Exception exception);
}
