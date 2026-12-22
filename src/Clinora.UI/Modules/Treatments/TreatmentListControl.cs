using Clinora.Business.Dtos;
using Clinora.Business.Security;
using Clinora.Business.Services;
using Clinora.UI.Common;

namespace Clinora.UI.Modules.Treatments;

public partial class TreatmentListControl : BaseModuleControl
{
    private readonly ITreatmentService _treatments;
    private readonly IUserSessionContext _session;
    private readonly IDialogFactory _dialogs;

    public TreatmentListControl(
        ITreatmentService treatments,
        IUserSessionContext session,
        IDialogFactory dialogs,
        ExceptionPresenter presenter)
    {
        _treatments = treatments;
        _session = session;
        _dialogs = dialogs;
        InitializeComponent();
        Attach(presenter);
        ListToolbar.Attach(layoutMain, viewControl, "Muayene ve Tedavi");
        GridHelpers.TranslateCells(viewControl);
        GridHelpers.ShowAsProgress(colControlProgress);

        var isDoctor = session.Current?.DoctorId is not null;
        checkMine.Checked = isDoctor;
        checkMine.Enabled = isDoctor;
        btnNewPlan.Enabled = session.Has(Permission.EditClinical);

        btnOpen.Click += (_, _) => OpenFocused();
        btnNewPlan.Click += OnNewPlan;
        btnRefresh.Click += (_, _) => Reload();
        checkMine.CheckedChanged += (_, _) => Reload();
        viewControl.DoubleClick += (_, _) => OpenFocused();
    }

    protected override async Task LoadDataAsync(CancellationToken cancellationToken)
    {
        var doctorId = checkMine.Checked ? _session.Current?.DoctorId : null;
        // In the own list the doctor column would repeat one name on every row.
        colControlDoctorName.Visible = doctorId is null;
        gridControl.DataSource = (await _treatments.ListAsync(doctorId, cancellationToken: cancellationToken)).ToList();
    }

    private void OpenFocused()
    {
        if (viewControl.Focused<TreatmentListItem>() is { } item)
        {
            Open(item.Id);
        }
    }

    private void Open(Guid treatmentId)
    {
        using var form = _dialogs.Create<TreatmentForm>(new TreatmentTarget(treatmentId));
        form.ShowDialog(FindForm());
        Reload();
    }

    private void OnNewPlan(object? sender, EventArgs e)
    {
        using var form = _dialogs.Create<TherapyPlanForm>();
        if (form.ShowDialog(FindForm()) == DialogResult.OK && form.CreatedId is { } id)
        {
            Open(id);
        }
    }
}
