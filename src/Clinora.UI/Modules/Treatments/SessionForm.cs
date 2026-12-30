using Clinora.Business.Dtos;
using Clinora.Business.Services;
using Clinora.Entities.Enums;
using Clinora.UI.Common;

namespace Clinora.UI.Modules.Treatments;

public partial class SessionForm : BaseEditForm
{
    private const string DefaultProcedure = "Egzersiz tedavisi";
    private const string OtherProcedure = "Diğer işlem...";
    private readonly ITreatmentService _treatments;
    private readonly PlanTarget _target;
    private readonly ExceptionPresenter _presenter;
    private IReadOnlyList<string> _known = [];
    private bool _asking;
    private string _procedure = string.Empty;
    private bool _hasPacemaker;

    public SessionForm(ITreatmentService treatments, ExceptionPresenter presenter, PlanTarget target)
    {
        _presenter = presenter;
        _treatments = treatments;
        _target = target;
        InitializeComponent();
        MarkRequired(dateDay, timeStart, comboProcedure);
        Attach(presenter);

        Prompts.UseHourMinute(timeStart);
        dateDay.EditValue = DateTime.Today.AddDays(1);
        timeStart.EditValue = DateTime.Today.AddHours(9);
        comboProcedure.EditValueChanged += (_, _) => OnProcedureChanged();
        btnSave.Click += OnSave;
        btnCancel.DialogResult = DialogResult.Cancel;
        CancelButton = btnCancel;
        AcceptButton = btnSave;
    }

    protected override string HeaderHint => "Seans, hekimin takvimine randevu olarak eklenir";

    protected override string SavedText => "Seans planlandı";

    protected override bool NamesPatient => true;

    protected override async Task LoadDataAsync(CancellationToken cancellationToken)
    {
        var plan = await _treatments.GetAsync(_target.PlanId, cancellationToken);
        ShowPatient(plan);
        _hasPacemaker = plan.Profile.HasPacemaker;
        var number = plan.Sessions.Count == 0 ? 1 : plan.Sessions.Max(s => s.SequenceNo) + 1;
        var booked = plan.Sessions.Count(s => s.Status != SessionStatus.Missed);
        SetHint(booked >= plan.PlannedSessionCount
            ? $"Planlanan {plan.PlannedSessionCount} seansın tamamı oluşturulmuş; yenisi için önce seans sayısını artırın"
            : $"{number}. seans; planın {plan.PlannedSessionCount} seansından {booked} tanesi oluşturulmuş");

        // Names already used in this plan stay available even when they are not in the list.
        _known = SessionProcedures.For(plan.Specialty);
        comboProcedure.Properties.Items.AddRange(_known.Union(plan.Sessions.Select(s => s.ProcedureName)).ToArray());
        comboProcedure.Properties.Items.Add(OtherProcedure);
        if (comboProcedure.Text.Length == 0)
        {
            comboProcedure.EditValue = _known.Contains(DefaultProcedure) ? DefaultProcedure : _known[0];
        }
    }

    private void OnProcedureChanged()
    {
        if (comboProcedure.Text == OtherProcedure)
        {
            // Asked after the list has closed.
            BeginInvoke(AskOther);
            return;
        }

        if (comboProcedure.Text != _procedure)
        {
            _procedure = comboProcedure.Text;
            _ = WarnAsync(_procedure);
        }
    }

    private void AskOther()
        => comboProcedure.EditValue = Prompts.AskReason(this, "Listede olmayan işlem", "İşlemin adı") ?? _procedure;

    /// <summary>Says at once that a procedure is dangerous, not only after "Planla" is pressed.</summary>
    private async Task WarnAsync(string procedure)
    {
        try
        {
            var risk = await _treatments.CheckProcedureAsync(_target.PlanId, procedure);
            if (IsDisposed || procedure != _procedure)
            {
                return;
            }

            ShowBanner(risk.Findings.Count > 0
                ? $"{Captions.Of(risk.Findings[0].Severity)} risk: {risk.Findings[0].ConflictsWith}. {risk.Findings[0].Explanation} {risk.Findings[0].Recommendation}"
                : _hasPacemaker && !_known.Contains(procedure)
                    ? "Bu işlem listede yok, bu yüzden güvenlik kuralları onu tanımayabilir. Hastada kalp pili var; uygunluğunu siz değerlendirin."
                    : string.Empty);
        }
        catch (Exception exception)
        {
            if (!IsDisposed)
            {
                _presenter.Present(exception, this);
            }
        }
    }

    private void OnSave(object? sender, EventArgs e)
    {
        var model = new SessionScheduleModel
        {
            TreatmentId = _target.PlanId,
            StartAt = Prompts.ToUtc(dateDay.EditValue, timeStart.EditValue),
            ProcedureName = comboProcedure.Text,
        };
        var fields = new Dictionary<string, Control>
        {
            [nameof(SessionScheduleModel.StartAt)] = timeStart,
            [nameof(SessionScheduleModel.ProcedureName)] = comboProcedure,
        };
        _ = SaveAsync(model, fields);
    }

    private async Task SaveAsync(SessionScheduleModel model, Dictionary<string, Control> fields)
    {
        // A double click must not ask for the reason twice.
        if (_asking)
        {
            return;
        }

        _asking = true;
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
        finally
        {
            _asking = false;
        }

        Save(errorProvider, fields, cancellationToken => _treatments.ScheduleSessionAsync(model, cancellationToken));
    }
}
