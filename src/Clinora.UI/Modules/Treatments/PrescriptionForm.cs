using System.ComponentModel;
using Clinora.Business.AI.Contracts;
using Clinora.Business.Dtos;
using Clinora.Business.Services;
using Clinora.UI.Common;

namespace Clinora.UI.Modules.Treatments;

/// <summary>Writes a prescription; a high or critical risk needs a written justification.</summary>
public partial class PrescriptionForm : BaseEditForm
{
    private readonly IPrescriptionService _prescriptions;
    private readonly IMedicationService _medications;
    private readonly ExceptionPresenter _presenter;
    private readonly TreatmentTarget _target;
    private readonly BindingList<PrescriptionRow> _rows = [];

    public PrescriptionForm(
        IPrescriptionService prescriptions,
        IMedicationService medications,
        ExceptionPresenter presenter,
        TreatmentTarget target)
    {
        _prescriptions = prescriptions;
        _medications = medications;
        _presenter = presenter;
        _target = target;
        InitializeComponent();
        Attach(presenter);

        GridHelpers.PromptForNewRows(viewItems);
        gridItems.DataSource = _rows;
        btnCheck.Click += (_, _) => Execute(async token => Show(await CheckAsync(token)));
        btnRemove.Click += (_, _) => viewItems.DeleteSelectedRows();
        btnSave.Click += (_, _) => _ = SaveAsync();
        btnCancel.DialogResult = DialogResult.Cancel;
        CancelButton = btnCancel;
    }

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

    private void Show(RiskAssessmentResult risk)
    {
        var lines = risk.Findings
            .Select(f => $"{Captions.Of(f.Severity)}: {f.Subject} / {f.ConflictsWith}. {f.Recommendation}");
        // This screen uses the deterministic rules only; it works without any network.
        // A scrolling box, so that no finding can be hidden by the size of the window.
        memoRisk.BackColor = risk.Findings.Count == 0 ? Color.Empty : Color.FromArgb(255, 205, 210);
        memoRisk.ForeColor = risk.Findings.Count == 0 ? Color.Empty : Color.FromArgb(33, 33, 33);
        memoRisk.Text = risk.Findings.Count == 0
            ? $"Güvenlik kuralı: {risk.Summary}"
            : "Güvenlik kuralı uyarısı" + Environment.NewLine + string.Join(Environment.NewLine, lines);
        if (risk.RequiresAcknowledgement)
        {
            alertControl.Show(this, "Kontrendikasyon uyarısı", risk.Summary);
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
