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
    private readonly ITreatmentService _treatments;
    private Dictionary<Guid, MedicationDto> _drugs = [];
    private bool _asking;
    private CancellationTokenSource? _aiRequest;
    private RiskAssessmentResult? _rules;
    private string? _aiOpinion;
    private IReadOnlyList<RiskFinding> _aiFindings = [];
    private string _checkedSelection = string.Empty;

    public PrescriptionForm(
        IPrescriptionService prescriptions,
        IMedicationService medications,
        IAIAnalysisService ai,
        ITreatmentService treatments,
        ExceptionPresenter presenter,
        TreatmentTarget target)
    {
        _prescriptions = prescriptions;
        _medications = medications;
        _ai = ai;
        _treatments = treatments;
        _presenter = presenter;
        _target = target;
        InitializeComponent();
        Attach(presenter);

        GridHelpers.PromptForNewRows(viewItems);
        viewItems.RowStyle += OnRowStyle;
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

    protected override bool NamesPatient => true;

    protected override string SavedText => "Reçete yazıldı";

    protected override async Task LoadDataAsync(CancellationToken cancellationToken)
    {
        ShowPatient(await _treatments.GetAsync(_target.TreatmentId, cancellationToken));
        var drugs = (await _medications.ListAsync(cancellationToken)).ToList();
        _drugs = drugs.ToDictionary(d => d.Id);
        repoItemsMedicationId.DataSource = drugs;
        repoItemsMedicationId.ValueMember = nameof(MedicationDto.Id);
        repoItemsMedicationId.DisplayMember = nameof(MedicationDto.TradeName);
        repoItemsMedicationIdView.Columns.Clear();
        repoItemsMedicationIdView.Columns.AddVisible(nameof(MedicationDto.TradeName), "İlaç");
        repoItemsMedicationIdView.Columns.AddVisible(nameof(MedicationDto.ActiveIngredient), "Etken Madde");
        Render();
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
        _aiFindings = [];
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
            _aiFindings = extra;
            _aiOpinion = response.IsOfflineFallback
                ? "Yapay zekâya ulaşılamadı; yalnızca güvenlik kuralları geçerli."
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

        var severity = Findings().Select(f => (RiskSeverity?)f.Severity).Max();
        ShowHeading(severity);
        var tone = severity is { } level ? ToneOf(level) : null;
        // A read-only editor takes its colours from an appearance of its own.
        var look = memoRisk.Properties.AppearanceReadOnly;
        look.BackColor = tone?.Back ?? Color.Empty;
        look.ForeColor = tone?.Fore ?? Color.Empty;
        look.Options.UseBackColor = look.Options.UseForeColor = tone is not null;
        viewItems.InvalidateRows();

        // A scrolling box, so that no finding can be hidden by the size of the window.
        memoRisk.Text = string.Join(Environment.NewLine + Environment.NewLine, parts);
        memoRisk.Properties.ScrollBars = memoRisk.Lines.Length > 4 ? ScrollBars.Vertical : ScrollBars.None;
    }

    private IEnumerable<RiskFinding> Findings() => (_rules?.Findings ?? []).Concat(_aiFindings);

    private static Tone ToneOf(RiskSeverity severity)
        => severity >= RiskSeverity.High ? Tone.Danger : severity == RiskSeverity.Moderate ? Tone.Warning : Tone.Info;

    /// <summary>The outcome in one line, so that a critical drug cannot be read as an ordinary note.</summary>
    private void ShowHeading(RiskSeverity? severity)
    {
        if (severity is not { } level)
        {
            PatientStrip.Paint(labelRisk, Tone.Neutral, "shield");
            labelRisk.Text = _checkedSelection.Length == 0
                ? "Güvenlik kontrolü: ilaç seçildiğinde sonuç burada görünür"
                : _rules is null ? "Güvenlik kontrolü yapılıyor..." : "Güvenlik kontrolü: kurallarda bilinen bir risk bulunmadı";
            return;
        }

        var worst = Findings().Where(f => f.Severity == level).ToList();
        var title = level switch
        {
            RiskSeverity.Critical => "KRİTİK",
            RiskSeverity.High => "YÜKSEK RİSK",
            RiskSeverity.Moderate => "DİKKAT",
            _ => "BİLGİ",
        };
        // The worst level is inverted: white on dark red stands out from every other strip.
        PatientStrip.Paint(labelRisk, level == RiskSeverity.Critical ? new Tone(Tone.Danger.Fore, Color.White) : ToneOf(level), "warning");
        var more = Findings().Count() - 1;
        labelRisk.Text = $"<b>{title}</b>      {PatientStrip.Plain(worst[0].Subject)} / {PatientStrip.Plain(worst[0].ConflictsWith)}"
            + (more > 0 ? $"      +{more} uyarı daha" : string.Empty);
    }

    /// <summary>Tints the drugs a finding is about.</summary>
    private void OnRowStyle(object sender, DevExpress.XtraGrid.Views.Grid.RowStyleEventArgs e)
    {
        if (viewItems.GetRow(e.RowHandle) is not PrescriptionRow { MedicationId: { } id } || !_drugs.TryGetValue(id, out var drug))
        {
            return;
        }

        var severity = Findings()
            .Where(f => IsAbout(f.Subject, drug) || IsAbout(f.ConflictsWith, drug))
            .Select(f => (RiskSeverity?)f.Severity)
            .Max();
        if (severity is { } level)
        {
            var tone = ToneOf(level);
            e.Appearance.BackColor = tone.Back;
            e.Appearance.ForeColor = tone.Fore;
            e.HighPriority = true;
        }

        static bool IsAbout(string text, MedicationDto drug)
            => string.Equals(text, drug.ActiveIngredient, StringComparison.OrdinalIgnoreCase)
                || string.Equals(text, drug.TradeName, StringComparison.OrdinalIgnoreCase);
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
        // A double click must not ask for the reason twice.
        if (_asking)
        {
            return;
        }

        _asking = true;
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
        finally
        {
            _asking = false;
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
