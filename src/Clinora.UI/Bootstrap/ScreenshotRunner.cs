using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using Clinora.Business.Dtos;
using Clinora.Business.Security;
using Clinora.Business.Services;
using Clinora.Entities.Common;
using Clinora.Entities.Enums;
using Clinora.Entities.Exceptions;
using Clinora.UI.Common;
using Clinora.UI.Modules.Ai;
using Clinora.UI.Modules.Organization;
using Clinora.UI.Modules.Patients;
using Clinora.UI.Modules.Scheduling;
using Clinora.UI.Modules.Treatments;
using Clinora.UI.Reports;
using Clinora.UI.Shell;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraPrinting;
using DevExpress.XtraReports.UI;
using DevExpress.XtraRichEdit;
using DevExpress.XtraTab;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Clinora.UI.Bootstrap;

/// <summary>
/// Opens the real windows one after another and saves a picture of each for the documents.
/// Only runs with <c>--capture-screenshots</c>, against a sample database of its own.
/// </summary>
internal sealed class ScreenshotRunner(IServiceProvider services, string folder)
{
    private const string Switch = "--capture-screenshots";

    /// <summary>The run opens records and signs in, so it must never reach the clinic's own database.</summary>
    internal const string SampleDatabase = "clinora_ekran";

    private static readonly Size MainSize = new(1440, 900);

    private readonly IDialogFactory _dialogs = services.GetRequiredService<IDialogFactory>();
    private readonly IAuthenticationService _authentication = services.GetRequiredService<IAuthenticationService>();
    private readonly string _password = services.GetRequiredService<IConfiguration>()["Seed:DemoPassword"] ?? string.Empty;

    private Guid? DoctorId => services.GetRequiredService<IUserSessionContext>().Current?.DoctorId;

    /// <summary>The folder given on the command line, or null in normal use.</summary>
    public static string? RequestedFolder(string[] args)
    {
        var argument = args.FirstOrDefault(a => a.StartsWith(Switch, StringComparison.OrdinalIgnoreCase));
        if (argument is null)
        {
            return null;
        }

        var value = argument[Switch.Length..].TrimStart('=').Trim('"');
        return Path.GetFullPath(value.Length == 0 ? Path.Combine("docs", "screenshots") : value);
    }

    public static bool IsSampleDatabase(string? connectionString)
    {
        var parts = new System.Data.Common.DbConnectionStringBuilder { ConnectionString = connectionString };
        return parts.TryGetValue("Database", out var name) && Equals(name?.ToString(), SampleDatabase);
    }

    /// <summary>Returns the exit code of the process.</summary>
    public static int Run(string folder)
    {
        using var provider = AppHost.BuildServices();
        var connection = provider.GetRequiredService<IConfiguration>()
            .GetConnectionString(Business.DependencyInjection.ConnectionStringName);
        if (!IsSampleDatabase(connection))
        {
            Console.Error.WriteLine($"Ekran görüntüleri yalnızca '{SampleDatabase}' veritabanıyla alınır. scripts\\capture-screenshots.ps1 dosyasını kullanın.");
            return 2;
        }

        Directory.CreateDirectory(folder);
        var exitCode = 0;
        using var context = new ApplicationContext();
        using var start = new System.Windows.Forms.Timer { Interval = 1 };
        start.Tick += async (_, _) =>
        {
            start.Stop();
            try
            {
                await new ScreenshotRunner(provider, folder).CaptureAllAsync();
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine(exception);
                exitCode = 1;
            }
            finally
            {
                context.ExitThread();
            }
        };
        start.Start();
        Application.Run(context);
        return exitCode;
    }

    private async Task CaptureAllAsync()
    {
        await CaptureStartAsync();

        await AsAsync("dr.aydin", async () =>
        {
            await CaptureModulesAsync(
                ("dashboard", "04-dashboard-hekim"), ("treatments", "08-muayene-ve-tedavi"), ("laboratory", "15-tetkik-listesi"),
                ("settings", "14-ayarlar"));
            await CaptureClinicalAsync();
            // After the consultation, so that the patient has a fresh report to show.
            await CaptureModulesAsync(("aireports", "09-ai-rapor-gecmisi"));
        });
        await AsAsync("dr.arslan", CaptureTherapyAsync);
        await AsAsync("kabul", async () =>
        {
            await CaptureModulesAsync(("today", "05-bugun"), ("patients", "06-hastalar"), ("calendar", "07-randevu-takvimi"));
            await CaptureAsync(_dialogs.Create<PatientEditForm>(new EditTarget(null)), "21-hasta-dogrulama", form =>
            {
                Part<SimpleButton>(form, "btnSave").PerformClick();
                return Task.CompletedTask;
            });
            await CaptureAsync(
                _dialogs.Create<AppointmentEditForm>(new AppointmentDraft(null, null, NextWorkday().AddHours(10))),
                "22-randevu",
                async form =>
                {
                    var patient = (await services.GetRequiredService<IPatientService>().SearchAsync("Ayşe Yılmaz"))[0];
                    var doctor = (await services.GetRequiredService<IDoctorService>().ListAsync()).First(d => d.FullName.Contains("Selin", StringComparison.Ordinal));
                    Part<SearchLookUpEdit>(form, "searchPatient").EditValue = patient.Id;
                    Part<LookUpEdit>(form, "lookDoctor").EditValue = doctor.Id;
                    Part<MemoEdit>(form, "memoReason").Text = "Kontrol muayenesi";
                    await Task.Delay(500);
                });
        });

        try
        {
            await _authentication.SignInAsync("dr.sahin", "Yanlis-Parola-1");
        }
        catch (DomainException)
        {
            // A refused sign-in, so that the activity log has one to show.
        }

        // Last, so that the activity log already shows what happened before.
        await AsAsync("admin", async () =>
        {
            await CaptureModulesAsync(
                ("dashboard", "03-dashboard"), ("doctors", "10-hekimler"), ("departments", "11-bolumler"),
                ("staff", "12-personel"), ("audit", "13-islem-gecmisi"));
            await CaptureOrganizationAsync();
        });
    }

    private async Task CaptureStartAsync()
    {
        using (var splash = _dialogs.Create<SplashForm>())
        {
            Show(splash);
            await Task.Delay(400);
            splash.Opacity = 1;
            Save(splash, "01-splash");

            // The splash prepares the database; it reports success through its result.
            for (var i = 0; splash.DialogResult != DialogResult.OK; i++)
            {
                if (i > 600)
                {
                    throw new InvalidOperationException("Örnek veritabanı bir dakika içinde hazırlanamadı.");
                }

                await Task.Delay(100);
            }
        }

        // A window without a bar is drawn completely only when it was created as a layered one, like the splash.
        var login = _dialogs.Create<LoginForm>();
        login.Opacity = 0.99;
        await CaptureAsync(login, "02-login", form =>
        {
            form.Opacity = 1;
            // A user name remembered on this computer does not belong in a public picture.
            Part<TextEdit>(form, "txtUsername").Text = string.Empty;
            Part<CheckEdit>(form, "checkRemember").Checked = false;
            return Task.CompletedTask;
        });
    }

    private async Task AsAsync(string username, Func<Task> work)
    {
        await _authentication.SignInAsync(username, _password);
        await work();
        _authentication.SignOut();
    }

    private async Task CaptureModulesAsync(params (string Key, string Name)[] modules)
    {
        using var main = _dialogs.Create<MainForm>();
        main.WindowState = FormWindowState.Normal;
        Show(main);
        main.Size = MainSize;
        await Task.Delay(900);
        foreach (var (key, name) in modules)
        {
            if (main.OpenModule(key) is null)
            {
                throw new InvalidOperationException($"'{key}' ekranı bu rolde açılmıyor.");
            }

            await Task.Delay(1100);
            if (main.OpenModule(key) is AiReportListControl reports)
            {
                reports.ShowPatient((await services.GetRequiredService<IPatientService>().SearchAsync("Ayşe Yılmaz"))[0].Id);
                await Task.Delay(900);
            }

            Save(main, name);
            if (main.OpenModule(key) is ExaminationsModule examinations)
            {
                Part<XtraTabControl>(examinations, "tabs").SelectedTabPage = Part<XtraTabPage>(examinations, "pageImaging");
                await Task.Delay(1100);
                Save(main, "16-goruntuleme-listesi");
            }
        }

        main.Close();
    }

    private async Task CaptureClinicalAsync()
    {
        var patients = services.GetRequiredService<IPatientService>();
        var treatments = services.GetRequiredService<ITreatmentService>();
        var patient = (await patients.SearchAsync("Ayşe Yılmaz"))[0];
        await CaptureAsync(_dialogs.Create<PatientEditForm>(new EditTarget(patient.Id)), "20-hasta-karti");

        var consultation = new TreatmentTarget(await treatments.OpenWalkInConsultationAsync(patient.Id));
        await CaptureAsync(_dialogs.Create<TreatmentForm>(consultation), "23-muayene", async form =>
        {
            Part<TextEdit>(form, "txtComplaint").Text = "Boğaz ağrısı";
            Part<MemoEdit>(form, "memoNotes").Text = "İki gündür boğaz ağrısı var, ateş yok. TA 120/80, nabız 84.";
            Part<TextEdit>(form, "txtDiagnosisCode").Text = "J02.9";
            Part<TextEdit>(form, "txtDiagnosisName").Text = "Akut farenjit";
            Part<SimpleButton>(form, "btnSave").PerformClick();
            await Task.Delay(1200);
        });
        var epicrisis = string.Empty;
        await CaptureAsync(_dialogs.Create<TreatmentForm>(consultation), "26-epikriz", async form =>
        {
            Part<XtraTabControl>(form, "tabs").SelectedTabPage = Part<XtraTabPage>(form, "pageEpicrisis");
            Part<SimpleButton>(form, "btnDraft").PerformClick();
            await Task.Delay(300);
            epicrisis = Part<RichEditControl>(form, "richEpicrisis").Text;
        });
        await CaptureAsync(
            _dialogs.Create<TreatmentForm>(consultation),
            "24-ai-copilot",
            async form =>
            {
                Part<SimpleButton>(form, "btnCopilot").PerformClick();
                await Task.Delay(500);
                Part<SimpleButton>(form, "btnAiSummary").PerformClick();
                await Task.Delay(800);
            },
            form => Part<Control>(form, "flyoutPanel"));
        var penicillin = (await services.GetRequiredService<IMedicationService>().ListAsync())
            .First(m => m.TradeName.StartsWith("Amoksisilin", StringComparison.OrdinalIgnoreCase));
        await CaptureAsync(_dialogs.Create<PrescriptionForm>(consultation), "25-recete-uyarisi", form =>
        {
            var view = Part<GridView>(form, "viewItems");
            view.AddNewRow();
            view.SetRowCellValue(view.FocusedRowHandle, "MedicationId", penicillin.Id);
            view.UpdateCurrentRow();
            return Task.CompletedTask;
        });

        await CaptureDocumentsAsync(treatments, consultation.TreatmentId, epicrisis);

        // The same call as after ten idle minutes, without the wait.
        await CaptureAsync(_dialogs.Create<LockForm>(), "35-kilit");
    }

    private async Task CaptureDocumentsAsync(ITreatmentService treatments, Guid consultationId, string epicrisisText)
    {
        TreatmentDetail? best = null;
        foreach (var item in (await treatments.ListAsync(DoctorId, TreatmentStatus.Completed)).Take(6))
        {
            var detail = await treatments.GetAsync(item.Id);
            if (best?.Prescriptions[0].Items.Count > 1)
            {
                break;
            }

            if (detail.Prescriptions.Count > 0
                && detail.Prescriptions[0].Items.Count > (best?.Prescriptions[0].Items.Count ?? 0))
            {
                best = detail;
            }
        }

        if (best is null)
        {
            throw new InvalidOperationException("Örnek veride reçetesi olan muayene yok.");
        }

        using var prescription = new PrescriptionReport(best, best.Prescriptions[0]);
        using var epicrisis = new EpicrisisReport(
            await treatments.GetAsync(consultationId), epicrisisText, ClinicTime.ToLocal(DateTime.UtcNow));
        SavePage(prescription, "40-pdf-recete");
        SavePage(epicrisis, "41-pdf-epikriz");
    }

    private async Task CaptureTherapyAsync()
    {
        var treatments = services.GetRequiredService<ITreatmentService>();
        // The furthest plan of this doctor; another doctor's plan could only be read.
        var open = await treatments.ListAsync(DoctorId, TreatmentStatus.InProgress);
        var plan = await treatments.GetAsync(open
            .Where(t => t.RecordType == "Seanslı tedavi planı")
            .OrderByDescending(t => t.Progress)
            .First().Id);

        await CaptureAsync(_dialogs.Create<TherapyPlanForm>(), "27-yeni-tedavi-plani", form =>
        {
            Part<SearchLookUpEdit>(form, "searchPatient").EditValue = plan.PatientId;
            Part<TextEdit>(form, "txtGoal").Text = "Bel ağrısının azaltılması ve hareketin artırılması";
            Part<TextEdit>(form, "txtComplaint").Text = "Bel ağrısı";
            Part<TextEdit>(form, "txtDiagnosisCode").Text = "M54.5";
            Part<TextEdit>(form, "txtDiagnosisName").Text = "Bel ağrısı";
            return Task.CompletedTask;
        });
        await CaptureAsync(_dialogs.Create<TreatmentForm>(new TreatmentTarget(plan.Id)), "28-tedavi-plani", form =>
        {
            Part<XtraTabControl>(form, "tabs").SelectedTabPage = Part<XtraTabPage>(form, "pageSessions");
            return Task.CompletedTask;
        });
        await CaptureLaboratoryAsync(plan.Id);
        await CaptureImagingAsync(plan.Id);
        // The seeded plan is fully booked; two more sessions leave room for the next one.
        await services.GetRequiredService<ITreatmentService>().ChangeSessionCountAsync(plan.Id, plan.Sessions.Count + 2);
        await CaptureAsync(_dialogs.Create<SessionForm>(new PlanTarget(plan.Id)), "29-seans-planla");
        await CaptureAsync(_dialogs.Create<SessionResultForm>(new SessionTarget(plan.Id, plan.Sessions.First(s => s.Status == SessionStatus.Planned).Id)), "30-seans-sonucu");
    }

    private async Task CaptureLaboratoryAsync(Guid planId)
    {
        var target = new TreatmentTarget(planId);
        await CaptureAsync(_dialogs.Create<TreatmentForm>(target), "36-tetkikler", form =>
        {
            Part<XtraTabControl>(form, "tabs").SelectedTabPage = Part<XtraTabPage>(form, "pageLaboratory");
            return Task.CompletedTask;
        });
        await CaptureAsync(_dialogs.Create<LabOrderForm>(target), "37-tetkik-iste", form =>
        {
            var tests = Part<GridView>(form, "viewTests");
            tests.SelectRow(tests.LocateByValue("Name", "Hemoglobin"));
            tests.SelectRow(tests.LocateByValue("Name", "Lökosit"));
            return Task.CompletedTask;
        });
        var order = await services.GetRequiredService<ILabService>().OrderAsync(new LabOrderRequest
        {
            TreatmentId = planId, TestCodes = ["HGB", "WBC", "CRP", "DVIT"],
        });
        await CaptureAsync(_dialogs.Create<LabResultForm>(new LabOrderTarget(order)), "38-tetkik-sonucu", form =>
        {
            var results = Part<GridView>(form, "viewResults");
            results.SetRowCellValue(0, "Value", 14.6m);
            results.SetRowCellValue(1, "Value", 11.8m);
            results.SetRowCellValue(2, "Value", 3.1m);
            return Task.CompletedTask;
        });
        var laboratory = services.GetRequiredService<ILabService>();
        await laboratory.EnterResultsAsync(new LabResultsModel
        {
            OrderId = order, Version = (await laboratory.GetOrderAsync(order)).Version,
            Values = new() { ["HGB"] = 14.6m, ["WBC"] = 11.8m, ["CRP"] = 3.1m, ["DVIT"] = 18.4m },
        });
        using var report = new LabReport(await laboratory.GetReportAsync(order));
        SavePage(report, "42-pdf-tetkik");
    }

    private async Task CaptureImagingAsync(Guid planId)
    {
        await CaptureAsync(_dialogs.Create<TreatmentForm>(new TreatmentTarget(planId, ShowImaging: true)), "39-goruntulemeler");

        var imaging = services.GetRequiredService<IImagingService>();
        var order = (await imaging.ListForPatientOfAsync(planId)).First(o => o.ImageCount > 0);
        await CaptureAsync(_dialogs.Create<ImagingReportForm>(new ImagingTarget(order.Id)), "44-goruntuleme-raporu");
        var detail = await imaging.GetAsync(order.Id);
        await CaptureAsync(
            _dialogs.Create<ImagingViewerForm>(new PictureTarget(detail.Images[0].FileName, detail.Images[0].Content)),
            "46-goruntu-buyutme");
        using (var report = new ImagingResultReport(detail))
        {
            SavePage(report, "45-pdf-goruntuleme", "1-2");
        }

        // The sample patient with a pacemaker, for whom the usual examination of the spine is dangerous.
        var patient = (await services.GetRequiredService<IPatientService>().SearchAsync("Ali Çelik"))[0];
        var visit = await services.GetRequiredService<ITreatmentService>().OpenWalkInConsultationAsync(patient.Id);
        await CaptureAsync(_dialogs.Create<ImagingOrderForm>(new TreatmentTarget(visit)), "43-goruntuleme-iste", form =>
        {
            Part<LookUpEdit>(form, "lookModality").EditValue = ImagingModality.Mri;
            Part<ComboBoxEdit>(form, "comboBodyPart").Text = "Bel omurgası";
            Part<MemoEdit>(form, "memoQuestion").Text = "Bacağa yayılan bel ağrısında disk fıtığı var mı?";
            return Task.CompletedTask;
        });
    }

    private async Task CaptureOrganizationAsync()
    {
        var doctor = (await services.GetRequiredService<IDoctorService>().ListAsync())[0];
        var department = (await services.GetRequiredService<IDepartmentService>().ListAsync()).First(d => d.Code == "DAH");
        var staff = (await services.GetRequiredService<IStaffService>().ListAsync())[0];
        await CaptureAsync(_dialogs.Create<DoctorEditForm>(new EditTarget(doctor.Id)), "31-hekim-karti");
        await CaptureAsync(_dialogs.Create<StaffEditForm>(new EditTarget(staff.Id)), "32-personel-karti");
        await CaptureAsync(
            _dialogs.Create<DepartmentEditForm>(new DepartmentEditModel
            {
                Id = department.Id, Name = department.Name, Code = department.Code,
                SupportsMultiSession = department.SupportsMultiSession,
                DefaultAppointmentMinutes = department.DefaultAppointmentMinutes,
                ColorArgb = department.ColorArgb, Version = department.Version,
            }),
            "33-bolum-karti");
        await CaptureAsync(
            _dialogs.Create<AccountForm>(new AccountDraft(new AccountOwner(doctor.Id, null), doctor.FullName)),
            "34-giris-hesabi");
    }

    /// <summary>Disposed rather than closed: the question about unsaved changes would wait for an answer.</summary>
    private async Task CaptureAsync(Form form, string name, Func<Form, Task>? prepare = null, Func<Form, Control>? overlay = null)
    {
        using (form)
        {
            Show(form);
            await Task.Delay(900);
            if (prepare is not null)
            {
                await prepare(form);
                await Task.Delay(700);
            }

            Save(form, name, overlay?.Invoke(form));
        }
    }

    /// <summary>Outside the visible desktop; the pictures do not depend on what else is open.</summary>
    private static void Show(Form form)
    {
        form.StartPosition = FormStartPosition.Manual;
        form.Location = new Point(-5000, 0);
        form.ShowInTaskbar = false;
        form.Show();
    }

    private void Save(Form form, string name, Control? overlay = null)
    {
        using var picture = Draw(form);
        if (overlay is not null)
        {
            // A flyout is a window of its own and is therefore missing from the picture of its owner.
            using var part = Draw(overlay);
            using var graphics = Graphics.FromImage(picture);
            var corner = overlay.PointToScreen(Point.Empty);
            graphics.DrawImageUnscaled(part, corner.X - form.Left, corner.Y - form.Top);
        }

        picture.Save(Target(name), ImageFormat.Png);
    }

    private static Bitmap Draw(Control control)
    {
        var picture = new Bitmap(control.Width, control.Height);
        using var graphics = Graphics.FromImage(picture);
        var context = graphics.GetHdc();
        try
        {
            const uint renderFullContent = 2;
            if (!PrintWindow(control.Handle, context, renderFullContent))
            {
                throw new InvalidOperationException($"{control.Name} çizilemedi.");
            }
        }
        finally
        {
            graphics.ReleaseHdc(context);
        }

        return picture;
    }

    private void SavePage(XtraReport report, string name, string pages = "1") => report.ExportToImage(
        Target(name),
        new ImageExportOptions(ImageFormat.Png)
        {
            ExportMode = ImageExportMode.SingleFilePageByPage, PageRange = pages, Resolution = 130, PageBorderWidth = 0,
        });

    private string Target(string name) => Path.Combine(folder, name + ".png");

    private static DateTime NextWorkday()
    {
        var day = DateTime.Today.AddDays(1);
        while (day.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
        {
            day = day.AddDays(1);
        }

        return day;
    }

    /// <summary>The designer keeps its controls private; only this tool looks inside.</summary>
    private static T Part<T>(Control form, string name)
        => form.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(form) is T part
            ? part
            : throw new InvalidOperationException($"{form.GetType().Name} içinde '{name}' yok.");

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool PrintWindow(IntPtr window, IntPtr deviceContext, uint flags);
}
