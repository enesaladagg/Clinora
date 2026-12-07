using Clinora.Business.Dtos;
using Clinora.Business.Services;
using Clinora.UI.Common;

namespace Clinora.UI.Modules.Treatments;

public partial class TherapyPlanForm : BaseEditForm
{
    private readonly ITreatmentService _treatments;
    private readonly IPatientService _patients;

    public TherapyPlanForm(ITreatmentService treatments, IPatientService patients, ExceptionPresenter presenter)
    {
        _treatments = treatments;
        _patients = patients;
        InitializeComponent();
        Attach(presenter);

        spinSessions.EditValue = 10;
        btnSave.Click += OnSave;
        btnCancel.DialogResult = DialogResult.Cancel;
        CancelButton = btnCancel;
    }

    public Guid? CreatedId { get; private set; }

    protected override async Task LoadDataAsync(CancellationToken cancellationToken)
    {
        var patients = await _patients.SearchAsync(null, take: 500, cancellationToken: cancellationToken);
        searchPatient.Properties.DataSource = patients.ToList();
        searchPatient.Properties.ValueMember = nameof(PatientListItem.Id);
        searchPatient.Properties.DisplayMember = nameof(PatientListItem.FullName);
        searchPatientView.Columns.Clear();
        searchPatientView.Columns.AddVisible(nameof(PatientListItem.FullName), "Ad Soyad");
        searchPatientView.Columns.AddVisible(nameof(PatientListItem.ProtocolNumber), "Protokol");
    }

    private void OnSave(object? sender, EventArgs e)
    {
        var model = new TherapyPlanModel
        {
            PatientId = searchPatient.EditValue as Guid? ?? Guid.Empty,
            PlannedSessionCount = spinSessions.EditValue is null ? 0 : Convert.ToInt32(spinSessions.EditValue),
            TherapyGoal = txtGoal.Text,
            ChiefComplaint = txtComplaint.Text,
            DiagnosisCode = txtDiagnosisCode.Text.Trim().ToUpperInvariant(),
            DiagnosisName = txtDiagnosisName.Text,
        };
        var fields = new Dictionary<string, Control>
        {
            [nameof(TherapyPlanModel.PatientId)] = searchPatient,
            [nameof(TherapyPlanModel.PlannedSessionCount)] = spinSessions,
            [nameof(TherapyPlanModel.TherapyGoal)] = txtGoal,
        };
        Save(errorProvider, fields, async cancellationToken =>
            CreatedId = await _treatments.CreateTherapyPlanAsync(model, cancellationToken));
    }
}
