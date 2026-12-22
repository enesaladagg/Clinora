using Clinora.Business.Services;
using Clinora.UI.Bootstrap;
using Clinora.UI.Common;
using Clinora.UI.Shell;
using DevExpress.XtraEditors;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Clinora.UI;

internal static class Program
{
    // Deliberately not "async Task Main": the continuation after the first await would leave the
    // STA thread that Windows Forms requires. Startup work is awaited inside SplashForm.
    [STAThread]
    private static int Main(string[] args)
    {
        var screenshots = ScreenshotRunner.RequestedFolder(args);
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        if (screenshots is not null)
        {
            // The first call wins: the pictures get the same size on every computer.
            Application.SetHighDpiMode(HighDpiMode.DpiUnaware);
        }

        ApplicationConfiguration.Initialize();
        UiSetup.Apply();
        FileLoggerProvider.RemoveOld(FileLoggerProvider.Folder, DateTime.Now);

        // Attached before anything else can fail, with a log of its own: the services may be what fails.
        using var startupLog = LoggerFactory.Create(logging => logging.AddProvider(new FileLoggerProvider()));
        var presenter = new ExceptionPresenter(startupLog.CreateLogger<ExceptionPresenter>());
        Application.ThreadException += (_, e) => presenter.Present(e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            if (e.ExceptionObject is Exception exception)
            {
                presenter.Present(exception);
            }
        };
        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            // Nobody waited for this work, so there is no action of the user to explain; it is only logged.
            presenter.Log(e.Exception);
            e.SetObserved();
        };

        if (!AppHost.HasLocalSettings())
        {
            XtraMessageBox.Show(
                "Veritabanı bağlantı ayarı bulunamadı. Uygulamayı doğrudan değil, Clinora kısayolundan açın; " +
                "kaynak koddan çalıştırıyorsanız Clinora-Baslat.cmd dosyasını kullanın.",
                "Clinora",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            return 0;
        }

        if (screenshots is not null)
        {
            return ScreenshotRunner.Run(screenshots);
        }

        using var services = AppHost.BuildServices();
        var dialogs = services.GetRequiredService<IDialogFactory>();
        using (var splash = dialogs.Create<SplashForm>())
        {
            if (splash.ShowDialog() != DialogResult.OK)
            {
                return 0;
            }
        }

        while (true)
        {
            using (var login = dialogs.Create<LoginForm>())
            {
                if (login.ShowDialog() != DialogResult.OK)
                {
                    return 0;
                }
            }

            using var main = dialogs.Create<MainForm>();
            Application.Run(main);
            services.GetRequiredService<IAuthenticationService>().SignOut();
            if (!main.SignOutRequested)
            {
                return 0;
            }
        }
    }
}
