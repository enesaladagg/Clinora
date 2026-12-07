using Clinora.Business.Dtos;
using Clinora.Business.Services;
using Clinora.UI.Common;

namespace Clinora.UI.Modules.Treatments;

public partial class SessionForm : BaseEditForm
{
    private readonly ITreatmentService _treatments;
    private readonly PlanTarget _target;

    public SessionForm(ITreatmentService treatments, ExceptionPresenter presenter, PlanTarget target)
    {
        _treatments = treatments;
        _target = target;
        InitializeComponent();
        Attach(presenter);

        Prompts.UseHourMinute(timeStart);
        dateDay.EditValue = DateTime.Today.AddDays(1);
        timeStart.EditValue = DateTime.Today.AddHours(9);
        txtProcedure.Text = "Egzersiz tedavisi";
        btnSave.Click += OnSave;
        btnCancel.DialogResult = DialogResult.Cancel;
        CancelButton = btnCancel;
    }

    private void OnSave(object? sender, EventArgs e)
    {
        var model = new SessionScheduleModel
        {
            TreatmentId = _target.PlanId,
            StartAt = Prompts.ToUtc(dateDay.EditValue, timeStart.EditValue),
            ProcedureName = txtProcedure.Text,
        };
        var fields = new Dictionary<string, Control>
        {
            [nameof(SessionScheduleModel.StartAt)] = timeStart,
            [nameof(SessionScheduleModel.ProcedureName)] = txtProcedure,
        };
        Save(errorProvider, fields, cancellationToken => _treatments.ScheduleSessionAsync(model, cancellationToken));
    }
}
