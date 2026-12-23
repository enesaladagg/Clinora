using Clinora.Business.Security;
using Clinora.Business.Services;
using Clinora.Entities.Enums;
using Clinora.UI.Common;

namespace Clinora.UI.Modules.Treatments;

/// <summary>Imaging examinations of all patients: which reports are still awaited and what the others found.</summary>
public partial class ImagingListControl : BaseModuleControl
{
    private readonly IImagingService _imaging;
    private readonly IUserSessionContext _session;
    private readonly IDialogFactory _dialogs;

    public ImagingListControl(
        IImagingService imaging,
        IUserSessionContext session,
        IDialogFactory dialogs,
        ExceptionPresenter presenter)
    {
        _imaging = imaging;
        _session = session;
        _dialogs = dialogs;
        InitializeComponent();
        Attach(presenter);
        ListToolbar.Attach(layoutMain, viewControl, "Görüntülemeler");
        GridHelpers.TranslateCells(viewControl);

        var isDoctor = session.Current?.DoctorId is not null;
        checkMine.Checked = isDoctor;
        checkMine.Enabled = isDoctor;

        btnOpen.Click += (_, _) => OpenRecord();
        btnImagingReport.Click += (_, _) => OpenReport();
        btnImagingPdf.Click += (_, _) => SavePdf();
        btnRefresh.Click += (_, _) => Reload();
        checkMine.CheckedChanged += (_, _) => Reload();
        checkWaiting.CheckedChanged += (_, _) => Reload();
        viewControl.DoubleClick += (_, _) => OpenRecord();
        viewControl.FocusedRowObjectChanged += (_, _) => UpdateButtons();
    }

    protected override async Task LoadDataAsync(CancellationToken cancellationToken)
    {
        var doctorId = checkMine.Checked ? _session.Current?.DoctorId : null;
        // In the own list the doctor column would repeat one name on every row.
        colControlDoctorName.Visible = doctorId is null;
        viewControl.Tag = checkWaiting.Checked
            ? "Rapor bekleyen görüntüleme yok."
            : "Henüz görüntüleme yok. Bir muayeneyi açıp Görüntüleme sekmesinden isteyebilirsiniz.";
        gridControl.DataSource = (await _imaging.ListAsync(doctorId, cancellationToken))
            .Where(o => !checkWaiting.Checked || o.Status == ImagingStatus.Requested)
            .Select(o => new ImagingRow(o)).ToList();
        UpdateButtons();
    }

    private void UpdateButtons()
    {
        var row = viewControl.Focused<ImagingRow>();
        btnOpen.Enabled = row is not null;
        btnImagingReport.Enabled = row is { CanOpen: true };
        btnImagingPdf.Enabled = row is { IsReported: true };
    }

    private void OpenRecord()
    {
        if (viewControl.Focused<ImagingRow>() is { } row)
        {
            using var form = _dialogs.Create<TreatmentForm>(new TreatmentTarget(row.TreatmentId, ShowImaging: true));
            form.ShowDialog(FindForm());
            Reload();
        }
    }

    private void OpenReport()
    {
        if (viewControl.Focused<ImagingRow>() is { } row)
        {
            using var form = _dialogs.Create<ImagingReportForm>(new ImagingTarget(row.Id));
            if (form.ShowDialog(FindForm()) == DialogResult.OK)
            {
                Reload();
            }
        }
    }

    private void SavePdf()
    {
        if (viewControl.Focused<ImagingRow>() is not { } row
            || ClinicalDocuments.AskPath(this, ClinicalDocuments.ImagingName(row.ProtocolNumber, row.OrderedAt)) is not { } path)
        {
            return;
        }

        Execute(token => ClinicalDocuments.SaveAsync(
            this, path, async file => await ClinicalDocuments.WriteImagingAsync(await _imaging.GetAsync(row.Id, token), file)));
    }
}
