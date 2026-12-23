using Clinora.Business.Dtos;
using Clinora.Business.Services;
using Clinora.UI.Common;

namespace Clinora.UI.Modules.Treatments;

public partial class TherapyPlanForm : BaseEditForm
{
    private readonly ITreatmentService _treatments;
    private readonly PatientPicker _picker;

    public TherapyPlanForm(ITreatmentService treatments, IPatientService patients, ExceptionPresenter presenter)
    {
        _treatments = treatments;
        InitializeComponent();
        MarkRequired(searchPatient, spinSessions, txtGoal);
        Attach(presenter);
        _picker = new PatientPicker(searchPatient, searchPatientView, patients);
        FormClosed += (_, _) => _picker.Dispose();

        spinSessions.EditValue = 10;
        btnSave.Click += OnSave;
        btnCancel.DialogResult = DialogResult.Cancel;
        CancelButton = btnCancel;
        AcceptButton = btnSave;
    }

    public Guid? CreatedId { get; private set; }

    protected override string HeaderHint => "Birden çok seansa yayılan tedaviler için";

    protected override string SavedText => "Tedavi planı oluşturuldu";

    protected override async Task LoadDataAsync(CancellationToken cancellationToken)
    {
        await _picker.LoadAsync(cancellationToken);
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
