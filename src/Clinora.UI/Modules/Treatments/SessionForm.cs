using Clinora.Business.Dtos;
using Clinora.Business.Services;
using Clinora.Entities.Enums;
using Clinora.UI.Common;

namespace Clinora.UI.Modules.Treatments;

public partial class SessionForm : BaseEditForm
{
    private readonly ITreatmentService _treatments;
    private readonly PlanTarget _target;
    private readonly ExceptionPresenter _presenter;

    public SessionForm(ITreatmentService treatments, ExceptionPresenter presenter, PlanTarget target)
    {
        _presenter = presenter;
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

    protected override string HeaderHint => "Seans, hekimin takvimine randevu olarak eklenir";

    protected override string SavedText => "Seans planlandı";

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
        _ = SaveAsync(model, fields);
    }

    private async Task SaveAsync(SessionScheduleModel model, Dictionary<string, Control> fields)
    {
        try
        {
            // Asked before the wait overlay of the save opens. A critical risk is refused by the save.
            var risk = await _treatments.CheckProcedureAsync(model.TreatmentId, model.ProcedureName);
            if (risk.OverallSeverity == RiskSeverity.High)
            {
                model.RiskAcknowledgementReason = Prompts.AskReason(this, "Riskli işlem: yine de planlanacaksa gerekçe girin");
                if (model.RiskAcknowledgementReason is null)
                {
                    return;
                }
            }
        }
        catch (Exception exception)
        {
            _presenter.Present(exception, this);
            return;
        }

        Save(errorProvider, fields, cancellationToken => _treatments.ScheduleSessionAsync(model, cancellationToken));
    }
}
