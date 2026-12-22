using Clinora.Business.Services;
using Clinora.UI.Bootstrap;
using Clinora.UI.Common;
using Clinora.UI.Shell;
using DevExpress.XtraEditors;
using Microsoft.Extensions.DependencyInjection;

namespace Clinora.UI;

internal static class Program
{
    // Deliberately not "async Task Main": the continuation after the first await would leave the
    // STA thread that Windows Forms requires. Startup work is awaited inside SplashForm.
    [STAThread]
    private static void Main()
    {
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        ApplicationConfiguration.Initialize();
        UiSetup.Apply();

        if (!AppHost.HasLocalSettings())
        {
            XtraMessageBox.Show(
                "Veritabanı bağlantı ayarı bulunamadı. Uygulamayı doğrudan değil, Clinora kısayolundan açın; " +
                "kaynak koddan çalıştırıyorsanız Clinora-Baslat.cmd dosyasını kullanın.",
                "Clinora",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            return;
        }

        using var services = AppHost.BuildServices();
        var presenter = services.GetRequiredService<ExceptionPresenter>();
        Application.ThreadException += (_, e) => presenter.Present(e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            if (e.ExceptionObject is Exception exception)
            {
                presenter.Present(exception);
            }
        };
        TaskScheduler.UnobservedTaskException += (_, e) => e.SetObserved();

        var dialogs = services.GetRequiredService<IDialogFactory>();
        using (var splash = dialogs.Create<SplashForm>())
        {
            if (splash.ShowDialog() != DialogResult.OK)
            {
                return;
            }
        }

        while (true)
        {
            using (var login = dialogs.Create<LoginForm>())
            {
                if (login.ShowDialog() != DialogResult.OK)
                {
                    return;
                }
            }

            using var main = dialogs.Create<MainForm>();
            Application.Run(main);
            services.GetRequiredService<IAuthenticationService>().SignOut();
            if (!main.SignOutRequested)
            {
                return;
            }
        }
    }
}
