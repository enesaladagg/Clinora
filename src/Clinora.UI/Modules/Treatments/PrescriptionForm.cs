using System.ComponentModel;
using Clinora.Business.AI.Contracts;
using Clinora.Business.Dtos;
using Clinora.Business.Services;
using Clinora.Entities.Enums;
using Clinora.UI.Common;

namespace Clinora.UI.Modules.Treatments;

/// <summary>
/// Writes a prescription. The safety rules run as drugs are chosen and decide whether a written
/// justification is needed; an AI second opinion is available on request.
/// </summary>
public partial class PrescriptionForm : BaseEditForm
{
    private readonly IPrescriptionService _prescriptions;
    private readonly IMedicationService _medications;
    private readonly ExceptionPresenter _presenter;
    private readonly TreatmentTarget _target;
    private readonly BindingList<PrescriptionRow> _rows = [];
    private readonly IAIAnalysisService _ai;
    private CancellationTokenSource? _aiRequest;
    private RiskAssessmentResult? _rules;
    private string? _aiOpinion;
    private bool _aiFoundRisk;
    private string _checkedSelection = string.Empty;

    public PrescriptionForm(
        IPrescriptionService prescriptions,
        IMedicationService medications,
        IAIAnalysisService ai,
        ExceptionPresenter presenter,
        TreatmentTarget target)
    {
        _prescriptions = prescriptions;
        _medications = medications;
        _ai = ai;
        _presenter = presenter;
        _target = target;
        InitializeComponent();
        Attach(presenter);

        GridHelpers.PromptForNewRows(viewItems);
        gridItems.DataSource = _rows;
        btnCheck.Click += (_, _) => Execute(async token => Show(await CheckAsync(token)));
        btnAiOpinion.Click += (_, _) => _ = AskAiAsync();
        btnRemove.Click += (_, _) => viewItems.DeleteSelectedRows();
        // The rules are checked the moment a drug is picked, changed or removed.
        repoItemsMedicationId.EditValueChanged += (_, _) => QueueLiveCheck();
        _rows.ListChanged += (_, _) => QueueLiveCheck();
        FormClosing += (_, _) => _aiRequest?.Cancel();
        btnSave.Click += (_, _) => _ = SaveAsync();
        btnCancel.DialogResult = DialogResult.Cancel;
        CancelButton = btnCancel;
    }

    protected override string HeaderHint => "İlaç seçildiği anda alerji ve etkileşim kuralları çalışır";

    protected override string SavedText => "Reçete yazıldı";

    protected override async Task LoadDataAsync(CancellationToken cancellationToken)
    {
        repoItemsMedicationId.DataSource = (await _medications.ListAsync(cancellationToken)).ToList();
        repoItemsMedicationId.ValueMember = nameof(MedicationDto.Id);
        repoItemsMedicationId.DisplayMember = nameof(MedicationDto.TradeName);
        repoItemsMedicationIdView.Columns.Clear();
        repoItemsMedicationIdView.Columns.AddVisible(nameof(MedicationDto.TradeName), "İlaç");
        repoItemsMedicationIdView.Columns.AddVisible(nameof(MedicationDto.ActiveIngredient), "Etken Madde");
    }

    private List<Guid> SelectedMedications()
    {
        viewItems.Commit();
        return _rows.Where(r => r.MedicationId is not null).Select(r => r.MedicationId!.Value).ToList();
    }

    private Task<RiskAssessmentResult> CheckAsync(CancellationToken cancellationToken)
        => _prescriptions.CheckAsync(_target.TreatmentId, SelectedMedications(), cancellationToken);

    private List<Guid> ChosenSoFar()
        => _rows.Where(r => r.MedicationId is not null).Select(r => r.MedicationId!.Value).Distinct().ToList();

    private void QueueLiveCheck()
    {
        if (IsHandleCreated && !IsDisposed)
        {
            // Runs after the grid has finished its own handling of the change.
            BeginInvoke(() => _ = LiveCheckAsync());
        }
    }

    private async Task LiveCheckAsync()
    {
        if (IsDisposed)
        {
            return;
        }

        viewItems.PostEditor();
        var drugs = ChosenSoFar();
        var selection = string.Join(',', drugs.Order());
        if (selection == _checkedSelection)
        {
            return;
        }

        // An opinion about another set of drugs must not stay on screen.
        _checkedSelection = selection;
        _aiRequest?.Cancel();
        _aiOpinion = null;
        _aiFoundRisk = false;
        _rules = null;
        Render();
        if (drugs.Count == 0)
        {
            return;
        }

        try
        {
            // No wait overlay: the doctor keeps typing while this runs.
            var risk = await _prescriptions.CheckAsync(_target.TreatmentId, drugs);
            if (!IsDisposed && selection == _checkedSelection)
            {
                Show(risk);
            }
        }
        catch (Exception exception)
        {
            if (!IsDisposed)
            {
                _presenter.Present(exception, this);
            }
        }
    }

    private async Task AskAiAsync()
    {
        viewItems.PostEditor();
        await LiveCheckAsync();
        var drugs = ChosenSoFar();
        if (drugs.Count == 0)
        {
            memoRisk.Text = "AI görüşü için önce en az bir ilaç seçin.";
            return;
        }

        var selection = _checkedSelection;
        using var request = new CancellationTokenSource();
        _aiRequest = request;
        btnAiOpinion.Enabled = false;
        _aiOpinion = "AI yanıtı bekleniyor...";
        Render();
        try
        {
            var response = await _ai.AssessRiskAsync(_target.TreatmentId, drugs, [], request.Token);
            if (IsDisposed || selection != _checkedSelection)
            {
                return;
            }

            var extra = response.Result.Findings.Where(f => f.Source == FindingSource.Ai).ToList();
            _aiFoundRisk = extra.Count > 0;
            _aiOpinion = response.IsOfflineFallback
                ? "Yapay zekaya ulaşılamadı; yalnızca güvenlik kuralları geçerli."
                : extra.Count == 0
                    ? $"AI ikinci görüş ({response.ProviderUsed}): kuralların dışında ek bir risk bildirmedi."
                    : $"AI ikinci görüş ({response.ProviderUsed}):" + Environment.NewLine
                        + string.Join(Environment.NewLine, extra.Select(Line));
            Render();
        }
        catch (OperationCanceledException)
        {
            // The selection changed or the window closed.
        }
        catch (Exception exception)
        {
            if (!IsDisposed)
            {
                _aiOpinion = null;
                Render();
                _presenter.Present(exception, this);
            }
        }
        finally
        {
            _aiRequest = null;
            if (!IsDisposed)
            {
                btnAiOpinion.Enabled = true;
            }
        }
    }

    private static string Line(RiskFinding finding)
        => $"{Captions.Of(finding.Severity)}: {finding.Subject} / {finding.ConflictsWith}. {finding.Recommendation}";

    private void Render()
    {
        var parts = new List<string>();
        if (_rules is { } rules)
        {
            parts.Add(rules.Findings.Count == 0
                ? $"Güvenlik kuralı: {rules.Summary}"
                : "Güvenlik kuralı uyarısı" + Environment.NewLine + string.Join(Environment.NewLine, rules.Findings.Select(Line)));
        }

        if (_aiOpinion is not null)
        {
            parts.Add(_aiOpinion);
        }

        // A scrolling box, so that no finding can be hidden by the size of the window.
        var warns = _rules?.Findings.Count > 0 || _aiFoundRisk;
        memoRisk.BackColor = warns ? Tone.Danger.Back : Color.Empty;
        memoRisk.ForeColor = warns ? Tone.Danger.Fore : Color.Empty;
        memoRisk.Text = string.Join(Environment.NewLine + Environment.NewLine, parts);
        memoRisk.Properties.ScrollBars = memoRisk.Lines.Length > 4 ? ScrollBars.Vertical : ScrollBars.None;
    }

    private void Show(RiskAssessmentResult risk)
    {
        _rules = risk;
        Render();
        if (risk.RequiresAcknowledgement)
        {
            Toast.Warn(this, "Kontrendikasyon uyarısı", risk.Summary);
        }
    }

    private async Task SaveAsync()
    {
        string? reason = null;
        try
        {
            // The question is asked before the wait overlay of the save opens.
            var risk = await CheckAsync(CancellationToken.None);
            Show(risk);
            if (risk.RequiresAcknowledgement)
            {
                reason = Prompts.AskReason(this, "Riskli reçete: yine de yazılacaksa gerekçe girin");
                if (reason is null)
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

        var request = new PrescriptionRequest
        {
            TreatmentId = _target.TreatmentId,
            Notes = txtNotes.Text,
            RiskAcknowledgementReason = reason,
            Items = _rows.Select(r => new PrescriptionItemModel
            {
                MedicationId = r.MedicationId ?? Guid.Empty,
                Dose = r.Dose ?? string.Empty,
                Frequency = r.Frequency ?? string.Empty,
                DurationDays = r.DurationDays,
                Instructions = r.Instructions,
            }).ToList(),
        };
        Save(errorProvider, new Dictionary<string, Control>(), token => _prescriptions.IssueAsync(request, token));
    }

    private sealed class PrescriptionRow
    {
        public Guid? MedicationId { get; set; }

        public string? Dose { get; set; } = "1 tablet";

        public string? Frequency { get; set; } = "Günde 2 kez";

        public int DurationDays { get; set; } = 7;

        public string? Instructions { get; set; }
    }
}
