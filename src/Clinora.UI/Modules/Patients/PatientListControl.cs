using Clinora.Business.Dtos;
using Clinora.Business.Services;
using Clinora.UI.Common;
using DevExpress.XtraGrid.Views.Grid;

namespace Clinora.UI.Modules.Patients;

/// <summary>Patient search with appointments and treatments as detail rows.</summary>
public partial class PatientListControl : BaseModuleControl
{
    private const string AppointmentsRelation = "Randevular";
    private const string TreatmentsRelation = "Tedaviler";

    private readonly IPatientService _patients;
    private readonly IDialogFactory _dialogs;

    // Detail rows are loaded the first time a patient is expanded.
    private readonly Dictionary<Guid, PatientHistory> _histories = [];

    public PatientListControl(IPatientService patients, IDialogFactory dialogs, ExceptionPresenter presenter)
    {
        _patients = patients;
        _dialogs = dialogs;
        InitializeComponent();
        Attach(presenter);
        GridHelpers.TranslateCells(gridView, viewAppointments, viewTreatments);

        btnNew.Click += (_, _) => Edit(null);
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

    protected override async Task LoadDataAsync(CancellationToken cancellationToken)
    {
        var rows = await _patients.SearchAsync(searchControl.Text, take: 500, cancellationToken: cancellationToken);
        _histories.Clear();
        gridControl.DataSource = rows.ToList();
    }

    private void OnSearchKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Enter)
        {
            e.SuppressKeyPress = true;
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

    private void Edit(Guid? id)
    {
        using var form = _dialogs.Create<PatientEditForm>(new EditTarget(id));
        if (form.ShowDialog(FindForm()) == DialogResult.OK)
        {
            Reload();
        }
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
