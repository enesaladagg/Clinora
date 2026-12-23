using Clinora.Business.Dtos;
using Clinora.Business.Security;
using Clinora.Business.Services;
using Clinora.UI.Common;

namespace Clinora.UI.Modules.Treatments;

/// <summary>Laboratory results of all patients: what is still awaited and which values are out of range.</summary>
public partial class LabListControl : BaseModuleControl
{
    private readonly ILabService _laboratory;
    private readonly IUserSessionContext _session;
    private readonly IDialogFactory _dialogs;

    public LabListControl(
        ILabService laboratory,
        IUserSessionContext session,
        IDialogFactory dialogs,
        ExceptionPresenter presenter)
    {
        _laboratory = laboratory;
        _session = session;
        _dialogs = dialogs;
        InitializeComponent();
        Attach(presenter);
        ListToolbar.Attach(layoutMain, viewControl, "Tetkikler");
        GridHelpers.TranslateCells(viewControl);
        LabGrid.Emphasize(viewControl, colControlValue);

        var isDoctor = session.Current?.DoctorId is not null;
        checkMine.Checked = isDoctor;
        checkMine.Enabled = isDoctor;

        btnOpen.Click += (_, _) => OpenRecord();
        btnLabResult.Click += (_, _) => EnterResults();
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
            ? "Sonuç bekleyen tetkik yok."
            : "Henüz tetkik yok. Bir muayeneyi açıp Tetkikler sekmesinden isteyebilirsiniz.";
        var rows = (await _laboratory.ListAsync(doctorId, cancellationToken)).Select(i => new LabListRow(i));
        gridControl.DataSource = rows.Where(r => !checkWaiting.Checked || r.IsWaiting).ToList();
        UpdateButtons();
    }

    private void UpdateButtons()
    {
        var row = viewControl.Focused<LabListRow>();
        btnOpen.Enabled = row is not null;
        btnLabResult.Enabled = row is { CanEnter: true };
    }

    private void OpenRecord()
    {
        if (viewControl.Focused<LabListRow>() is { } row)
        {
            using var form = _dialogs.Create<TreatmentForm>(new TreatmentTarget(row.TreatmentId, ShowLaboratory: true));
            form.ShowDialog(FindForm());
            Reload();
        }
    }

    private void EnterResults()
    {
        if (viewControl.Focused<LabListRow>() is { } row)
        {
            using var form = _dialogs.Create<LabResultForm>(new LabOrderTarget(row.OrderId));
            if (form.ShowDialog(FindForm()) == DialogResult.OK)
            {
                Reload();
            }
        }
    }
}
