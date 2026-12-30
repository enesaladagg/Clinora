using Clinora.Business.Dtos;
using Clinora.Business.Security;
using Clinora.Business.Services;
using Clinora.UI.Common;
using Clinora.UI.Modules.Scheduling;
using Clinora.UI.Modules.Treatments;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraLayout.Utils;

namespace Clinora.UI.Modules.Patients;

/// <summary>Patient search with appointments and treatments as detail rows.</summary>
public partial class PatientListControl : BaseModuleControl, ICreatesRecords
{
    private readonly System.Windows.Forms.Timer _typing = new() { Interval = 350 };
    private const string AppointmentsRelation = "Randevular";
    private const string TreatmentsRelation = "Tedaviler";
    private const int ListLimit = 500;

    private readonly IPatientService _patients;
    private readonly ITreatmentService _treatments;
    private readonly IDialogFactory _dialogs;
    private readonly IUserSessionContext _session;

    // Detail rows are loaded the first time a patient is expanded.
    private readonly Dictionary<Guid, PatientHistory> _histories = [];

    public PatientListControl(
        IPatientService patients,
        ITreatmentService treatments,
        IUserSessionContext session,
        IDialogFactory dialogs,
        ExceptionPresenter presenter)
    {
        _patients = patients;
        _treatments = treatments;
        _dialogs = dialogs;
        _session = session;
        InitializeComponent();
        Attach(presenter);
        ListToolbar.Attach(layoutControl, gridView, "Hastalar", search: false);
        GridHelpers.MaskIdentity(colgridViewNationalId);
        colgridViewAge.AppearanceCell.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Near;
        // The list follows the typing; Enter still searches at once.
        _typing.Tick += (_, _) =>
        {
            _typing.Stop();
            Reload();
        };
        searchControl.EditValueChanged += (_, _) =>
        {
            _typing.Stop();
            _typing.Start();
        };
        Disposed += (_, _) => _typing.Dispose();
        GridHelpers.TranslateCells(gridView, viewAppointments, viewTreatments);
        GridHelpers.ShowAsProgress(colTreatmentsProgress);

        // Only doctors open a consultation, for patients who came without an appointment.
        itemBtnExamine.Visibility = session.Has(Permission.EditClinical)
            ? LayoutVisibility.Always
            : LayoutVisibility.Never;
        btnExamine.Click += OnExamine;

        itemBtnAppointment.Visibility = session.Has(Permission.ManageAppointments)
            ? LayoutVisibility.Always
            : LayoutVisibility.Never;
        btnAppointment.Click += OnGiveAppointment;

        itemBtnNew.Visibility = itemBtnDelete.Visibility = session.Has(Permission.RegisterPatients)
            ? LayoutVisibility.Always
            : LayoutVisibility.Never;
        CloseGaps();

        // A past record opens from the patient's own history; the detail views are templates of every row's clone.
        viewTreatments.DoubleClick += OnTreatmentDoubleClick;

        btnNew.Click += (_, _) => CreateNew();
        btnEdit.Click += (_, _) => EditFocused();
        btnDelete.Click += OnDelete;
        btnRefresh.Click += (_, _) => Reload();
        gridView.DoubleClick += (_, _) => EditFocused();
        searchControl.KeyDown += OnSearchKeyDown;

        gridView.MasterRowGetRelationCount += (_, e) => e.RelationCount = 2;
        gridView.MasterRowGetRelationName += (_, e) =>
            e.RelationName = e.RelationIndex == 0 ? AppointmentsRelation : TreatmentsRelation;
        gridView.MasterRowGetRelationDisplayCaption += (_, e) =>
            e.RelationName = e.RelationIndex == 0 ? AppointmentsRelation : TreatmentsRelation;
        gridView.MasterRowEmpty += (_, e) => e.IsEmpty = false;
        gridView.MasterRowExpanding += OnExpanding;
        gridView.MasterRowGetChildList += OnGetChildList;
    }

    // Expanded history rows would collapse.
    protected override bool RefreshOnActivate => false;

    protected override async Task LoadDataAsync(CancellationToken cancellationToken)
    {
        var rows = await _patients.SearchAsync(searchControl.Text, take: ListLimit, cancellationToken: cancellationToken);
        _histories.Clear();
        gridControl.DataSource = rows.ToList();

        // A cut-off list must say so, otherwise a missing patient looks like an unregistered one.
        gridView.OptionsView.ShowViewCaption = rows.Count >= ListLimit;
        gridView.ViewCaption = $"İlk {ListLimit} hasta gösteriliyor; aradığınız hasta yoksa adını, protokol veya T.C. numarasını yazıp Enter'a basın.";
    }

    private void OnSearchKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Enter)
        {
            e.SuppressKeyPress = true;
            _typing.Stop();
            Reload();
        }
    }

    private void EditFocused()
    {
        if (gridView.Focused<PatientListItem>() is { } patient)
        {
            Edit(patient.Id);
        }
    }

    public void CreateNew()
    {
        // Ctrl+N reaches this without the button.
        if (_session.Has(Permission.RegisterPatients))
        {
            Edit(null);
        }
    }

    /// <summary>A column keeps its room when its button is hidden, so the hidden ones move behind the others.</summary>
    private void CloseGaps()
    {
        var order = new[] { itemBtnNew, itemBtnEdit, itemBtnDelete, itemBtnRefresh, itemBtnAppointment, itemBtnExamine }
            .OrderBy(i => i.Visibility == LayoutVisibility.Never)
            .ToArray();
        var columns = rootGroup.OptionsTableLayoutGroup.ColumnDefinitions;
        var widths = order.Select(i => columns[i.OptionsTableLayoutItem.ColumnIndex].Width).ToArray();
        layoutControl.BeginUpdate();
        for (var i = 0; i < order.Length; i++)
        {
            order[i].OptionsTableLayoutItem.ColumnIndex = i;
            columns[i].Width = widths[i];
        }

        layoutControl.EndUpdate();
    }

    /// <summary>Lists the patients matching a text typed elsewhere, such as the main window search box.</summary>
    public void Search(string text)
    {
        searchControl.Text = text;
        _typing.Stop();
        Reload();
    }

    private void Edit(Guid? id)
    {
        using var form = _dialogs.Create<PatientEditForm>(new EditTarget(id));
        if (form.ShowDialog(FindForm()) == DialogResult.OK)
        {
            Reload();
        }
    }

    private void OnExamine(object? sender, EventArgs e)
    {
        if (gridView.Focused<PatientListItem>() is not { } patient
            || !GridHelpers.Confirm(this, $"{patient.FullName} için randevusuz muayene açılsın mı?"))
        {
            return;
        }

        Execute(async cancellationToken =>
        {
            var id = await _treatments.OpenWalkInConsultationAsync(patient.Id, cancellationToken);

            // Posted so that the wait overlay is closed before the dialog opens.
            BeginInvoke(() =>
            {
                using var form = _dialogs.Create<TreatmentForm>(new TreatmentTarget(id));
                form.ShowDialog(FindForm());
                Reload();
            });
        });
    }

    private void OnGiveAppointment(object? sender, EventArgs e)
    {
        if (gridView.Focused<PatientListItem>() is not { } patient)
        {
            return;
        }

        using var form = _dialogs.Create<AppointmentEditForm>(
            new AppointmentDraft(null, _session.Current?.DoctorId, null, patient.Id));
        if (form.ShowDialog(FindForm()) == DialogResult.OK)
        {
            // The patient's detail rows are read again the next time they are expanded.
            _histories.Remove(patient.Id);
            Reload();
        }
    }

    private void OnTreatmentDoubleClick(object? sender, EventArgs e)
    {
        var view = (GridView)sender!;
        var point = view.GridControl.PointToClient(Control.MousePosition);
        if (!view.CalcHitInfo(point).InRow || view.Focused<PatientTreatmentRow>() is not { } row)
        {
            return;
        }

        Execute(_ =>
        {
            // Posted so that the wait panel is gone before the dialog opens.
            BeginInvoke(() =>
            {
                using var form = _dialogs.Create<TreatmentForm>(new TreatmentTarget(row.Id));
                form.ShowDialog(FindForm());
                _histories.Clear();
                Reload();
            });
            return Task.CompletedTask;
        });
    }

    private void OnDelete(object? sender, EventArgs e)
    {
        if (gridView.Focused<PatientListItem>() is { } patient
            && GridHelpers.Confirm(this, $"{patient.FullName} adlı hasta silinsin mi?"))
        {
            Execute(async cancellationToken =>
            {
                await _patients.DeleteAsync(patient.Id, cancellationToken);
                await LoadDataAsync(cancellationToken);
            });
        }
    }

    private void OnExpanding(object sender, MasterRowCanExpandEventArgs e)
    {
        if (gridView.GetRow(e.RowHandle) is not PatientListItem patient || _histories.ContainsKey(patient.Id))
        {
            return;
        }

        // Expansion is postponed until the details have arrived.
        e.Allow = false;
        var rowHandle = e.RowHandle;
        Execute(async cancellationToken =>
        {
            _histories[patient.Id] = await _patients.GetHistoryAsync(patient.Id, cancellationToken);
            gridView.ExpandMasterRow(rowHandle);
        });
    }

    private void OnGetChildList(object sender, MasterRowGetChildListEventArgs e)
    {
        if (gridView.GetRow(e.RowHandle) is PatientListItem patient
            && _histories.TryGetValue(patient.Id, out var history))
        {
            e.ChildList = e.RelationIndex == 0
                ? history.Appointments.ToList()
                : history.Treatments.ToList();
        }
    }
}
