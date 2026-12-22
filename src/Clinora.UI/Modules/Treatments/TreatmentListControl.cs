using Clinora.Business.Dtos;
using Clinora.Business.Security;
using Clinora.Business.Services;
using Clinora.UI.Common;
using DevExpress.XtraLayout;
using DevExpress.XtraLayout.Utils;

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
        ShowNewPlan(false);

        btnOpen.Click += (_, _) => OpenFocused();
        btnNewPlan.Click += OnNewPlan;
        btnRefresh.Click += (_, _) => Reload();
        checkMine.CheckedChanged += (_, _) => Reload();
        viewControl.DoubleClick += (_, _) => OpenFocused();
    }

    protected override async Task LoadDataAsync(CancellationToken cancellationToken)
    {
        ShowNewPlan(await _treatments.CanCreateTherapyPlanAsync(cancellationToken));
        var doctorId = checkMine.Checked ? _session.Current?.DoctorId : null;
        // In the own list the doctor column would repeat one name on every row.
        colControlDoctorName.Visible = doctorId is null;
        gridControl.DataSource = (await _treatments.ListAsync(doctorId, cancellationToken: cancellationToken)).ToList();
    }

    /// <summary>Doctors of departments without session treatment never see the button, so no form is filled in vain.</summary>
    private void ShowNewPlan(bool allowed)
    {
        btnNewPlan.Enabled = allowed;
        if (allowed == (itemBtnNewPlan.Visibility == LayoutVisibility.Always))
        {
            return;
        }

        // A column keeps its room when its button is hidden, so the hidden one moves behind the others.
        BaseLayoutItem[] order = allowed
            ? [itemBtnNewPlan, itemBtnOpen, itemBtnRefresh, itemCheckMine]
            : [itemBtnOpen, itemBtnRefresh, itemCheckMine, itemBtnNewPlan];
        var columns = layoutMainRoot.OptionsTableLayoutGroup.ColumnDefinitions;
        var widths = order.Select(i => columns[i.OptionsTableLayoutItem.ColumnIndex].Width).ToArray();
        layoutMain.BeginUpdate();
        itemBtnNewPlan.Visibility = allowed ? LayoutVisibility.Always : LayoutVisibility.Never;
        for (var i = 0; i < order.Length; i++)
        {
            order[i].OptionsTableLayoutItem.ColumnIndex = i;
            columns[i].Width = widths[i];
        }

        layoutMain.EndUpdate();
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
