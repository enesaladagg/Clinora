using System.Text;
using Clinora.Business.AI.Contracts;
using Clinora.Business.Services;
using Clinora.Entities.Enums;
using Clinora.UI.Common;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraLayout.Utils;

namespace Clinora.UI.Modules.Treatments;

/// <summary>AI copilot panel. Suggestions reach the record only when the doctor applies them.</summary>
public partial class TreatmentForm
{
    private readonly IAIAnalysisService _ai;
    private readonly IAiReportService _reports;
    private readonly IMedicationService _medications;
    private readonly ExceptionPresenter _presenter;
    private CancellationTokenSource? _aiRequest;
    private Action? _applySuggestion;
    private Guid? _suggestionReport;

    private void InitializeCopilot()
    {
        btnCopilot.Click += (_, _) => ShowCopilot();
        btnAiClose.Click += (_, _) => flyoutPanel.HidePopup();
        btnAiCancel.Click += (_, _) => _aiRequest?.Cancel();
        btnAiSummary.Click += (_, _) => _ = SummarizeAsync();
        btnAiParse.Click += (_, _) => _ = ParseAsync();
        btnAiRisk.Click += (_, _) => _ = AssessAsync();
        btnAiCare.Click += (_, _) => _ = PostCareAsync();
        btnAiApply.Click += (_, _) => _ = ApplyAsync();
        memoAiResult.Properties.ReadOnly = true;
        SetBusy(false);
    }

    private async Task LoadCopilotAsync(CancellationToken cancellationToken)
    {
        labelProvider.Text = _ai.PreferredProvider switch
        {
            AiProviderKind.Gemini => "Motor: Gemini AI",
            AiProviderKind.Groq => "Motor: Groq AI",
            _ => "Çevrimdışı Demo Motoru Aktif",
        };

        checkedDrugs.Properties.Items.Clear();
        foreach (var medication in await _medications.ListAsync(cancellationToken))
        {
            checkedDrugs.Properties.Items.Add(medication.Id, medication.TradeName);
        }
    }

    private void ShowCopilot()
    {
        if (string.IsNullOrWhiteSpace(memoAiNote.Text))
        {
            memoAiNote.Text = memoNotes.Text;
        }

        flyoutPanel.ShowPopup();
    }

    private Task SummarizeAsync() => RunAiAsync(async token =>
    {
        var response = await _ai.SummarizePatientAsync(_treatmentId, token);
        var result = response.Result;
        var text = new StringBuilder().AppendLine(result.Overview);
        if (result.Highlights.Count > 0)
        {
            text.AppendLine().AppendLine("Dikkat:");
            foreach (var highlight in result.Highlights)
            {
                text.AppendLine($"- {highlight}");
            }
        }

        if (result.FollowUps.Count > 0)
        {
            text.AppendLine().AppendLine("Bu muayenede bakılacaklar:");
            foreach (var followUp in result.FollowUps)
            {
                text.AppendLine($"- {followUp}");
            }
        }

        // Reading aid only; applying it records that the doctor saw it.
        Present(response, text.ToString(), () => { });
    });

    private Task ParseAsync() => RunAiAsync(async token =>
    {
        var response = await _ai.ParseClinicalNoteAsync(_treatmentId, memoAiNote.Text, token);
        var result = response.Result;
        var text = new StringBuilder()
            .AppendLine($"Şikâyet: {result.ChiefComplaint}")
            .AppendLine($"Bulgular: {string.Join("; ", result.ObjectiveFindings)}")
            .AppendLine($"Ön değerlendirme: {result.PreliminaryAssessment}")
            .AppendLine("Önerilen tetkikler:");
        foreach (var test in result.RecommendedTests)
        {
            text.AppendLine($"- {test.Name}: {test.Rationale}");
        }

        Present(response, text.ToString(), () =>
        {
            txtComplaint.Text = result.ChiefComplaint;
            var summary = text.ToString().TrimEnd();
            memoNotes.Text = string.IsNullOrWhiteSpace(memoNotes.Text)
                ? summary
                : memoNotes.Text + Environment.NewLine + Environment.NewLine + summary;
        });
    });

    private Task AssessAsync() => RunAiAsync(async token =>
    {
        var drugs = checkedDrugs.Properties.Items.Cast<CheckedListBoxItem>()
            .Where(i => i.CheckState == CheckState.Checked)
            .Select(i => (Guid)i.Value)
            .ToList();
        var procedures = _detail?.Sessions.Select(s => s.ProcedureName).Distinct().ToList() ?? [];

        var response = await _ai.AssessRiskAsync(_treatmentId, drugs, procedures, token);
        var result = response.Result;
        var text = new StringBuilder().AppendLine(result.Summary);
        foreach (var finding in result.Findings)
        {
            var source = finding.Source == FindingSource.Ai
                ? $"{Captions.Of(finding.Source)}: {response.ProviderUsed}"
                : Captions.Of(finding.Source);
            text.AppendLine()
                .AppendLine($"[{Captions.Of(finding.Severity)}] {finding.Subject} / {finding.ConflictsWith}")
                .AppendLine($"Kaynak: {source}")
                .AppendLine(finding.Explanation)
                .AppendLine($"Öneri: {finding.Recommendation}");
        }

        // Says whether a model looked at all, so rule results are not mistaken for AI agreement.
        text.AppendLine().AppendLine(response.IsOfflineFallback
            ? "Yapay zekaya ulaşılamadı; yalnızca güvenlik kuralları çalıştı."
            : result.Findings.Any(f => f.Source == FindingSource.Ai)
                ? $"{response.ProviderUsed} yukarıdaki ek uyarıları bildirdi."
                : $"{response.ProviderUsed} kuralların dışında ek bir risk bildirmedi.");

        // A risk assessment is information only; applying it records the review.
        Present(response, text.ToString(), () => { });
        if (result.RequiresAcknowledgement)
        {
            alertControl.Show(this, "Kontrendikasyon uyarısı", result.Summary);
        }
    });

    private Task PostCareAsync() => RunAiAsync(async token =>
    {
        // The instructions are built from the saved diagnosis and prescriptions.
        await SaveClinicalAsync(token);
        await RefreshAsync(token);

        var response = await _ai.GeneratePostCareAsync(_treatmentId, token);
        var result = response.Result;
        var text = new StringBuilder().AppendLine(result.Summary).AppendLine().AppendLine("Yapmanız gerekenler:");
        foreach (var instruction in result.Instructions)
        {
            text.AppendLine($"- {instruction}");
        }

        text.AppendLine().AppendLine("Bu durumlarda başvurun:");
        foreach (var warning in result.WarningSigns)
        {
            text.AppendLine($"- {warning}");
        }

        text.AppendLine().AppendLine("Takip:");
        foreach (var step in result.FollowUpTimeline)
        {
            text.AppendLine($"- {step.DayOffset}. gün: {step.Action}");
        }

        Present(response, text.ToString(), () =>
        {
            richEpicrisis.Document.AppendText(Environment.NewLine + Environment.NewLine + text);
            MarkChanged();
        });
    });

    private void Present<T>(AiResponse<T> response, string text, Action apply)
    {
        labelProvider.Text = response.IsOfflineFallback
            ? "Çevrimdışı Demo Motoru Aktif"
            : $"Yanıtlayan: {response.ProviderUsed} ({response.LatencyMs} ms)";
        memoAiResult.Text = text;
        _applySuggestion = apply;
        _suggestionReport = response.ReportId;
        btnAiApply.Enabled = true;
    }

    private async Task ApplyAsync()
    {
        if (_applySuggestion is not { } apply)
        {
            return;
        }

        if (_canEdit)
        {
            apply();
        }

        btnAiApply.Enabled = false;
        _applySuggestion = null;
        if (_suggestionReport is { } report)
        {
            await RunAiAsync(token => _reports.MarkReviewedAsync(report, token));
        }
    }

    private async Task RunAiAsync(Func<CancellationToken, Task> work)
    {
        if (_aiRequest is not null)
        {
            return;
        }

        using var request = new CancellationTokenSource();
        _aiRequest = request;
        SetBusy(true);
        try
        {
            await work(request.Token);
        }
        catch (OperationCanceledException)
        {
            memoAiResult.Text = "İstek iptal edildi.";
        }
        catch (Exception exception)
        {
            if (!IsDisposed)
            {
                _presenter.Present(exception, this);
            }
        }
        finally
        {
            _aiRequest = null;
            if (!IsDisposed)
            {
                SetBusy(false);
            }
        }
    }

    private void SetBusy(bool busy)
    {
        itemProgressAi.Visibility = busy ? LayoutVisibility.Always : LayoutVisibility.Never;
        btnAiSummary.Enabled = !busy;
        btnAiParse.Enabled = !busy;
        btnAiRisk.Enabled = !busy;
        btnAiCare.Enabled = !busy;
        btnAiCancel.Enabled = busy;
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (HasUnsavedChanges && _canEdit
            && !GridHelpers.Confirm(this, "Kaydedilmemiş değişiklikler var. Kaydetmeden kapatılsın mı?"))
        {
            e.Cancel = true;
            return;
        }

        _aiRequest?.Cancel();
        flyoutPanel.HidePopup();
        base.OnFormClosing(e);
    }
}
