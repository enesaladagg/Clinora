using Clinora.Business;
using DevExpress.XtraEditors;
using Microsoft.Extensions.Logging;

namespace Clinora.UI.Shell;

/// <summary>Migrates and seeds the database while showing progress.</summary>
public partial class SplashForm : XtraForm
{
    private readonly IDatabaseStartup _startup;
    private readonly ILogger<SplashForm> _logger;

    public SplashForm(IDatabaseStartup startup, ILogger<SplashForm> logger)
    {
        _startup = startup;
        _logger = logger;
        InitializeComponent();
    }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        while (!IsDisposed)
        {
            try
            {
                await _startup.InitializeAsync();
                DialogResult = DialogResult.OK;
                return;
            }
            catch (Exception exception)
            {
                LogFailure(_logger, exception);
                var answer = XtraMessageBox.Show(
                    this,
                    "Veritabanına bağlanılamadı." + Environment.NewLine + Environment.NewLine +
                    "Docker Desktop'ın açık olduğundan emin olun ve proje klasöründe şu komutu çalıştırın:" +
                    Environment.NewLine + "docker compose up -d postgres",
                    "Başlatılamadı",
                    MessageBoxButtons.RetryCancel,
                    MessageBoxIcon.Error);
                if (answer != DialogResult.Retry)
                {
                    DialogResult = DialogResult.Cancel;
                    return;
                }
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Database startup failed")]
    private static partial void LogFailure(ILogger logger, Exception exception);
}
