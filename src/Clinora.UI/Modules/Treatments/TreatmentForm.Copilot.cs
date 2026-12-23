using System.Text;
using Clinora.Business.AI.Contracts;
using Clinora.Entities.Common;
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
    private const string TransferCaption = "Sonucu Kayda Aktar";
    private const string ReviewCaption = "Okudum, Onayla";
    private const int PreviewRow = 2;
    private const string SummaryCaption = "AI Hasta Özeti";
    private const string LiveCaption = "Öneriyi Aç";
    // Live suggestions start once the doctor pauses; short fragments are not worth a request.
    private const int LiveDelayMs = 3000;
    private const int LiveMinLength = 30;
    private readonly System.Windows.Forms.Timer _liveTimer = new() { Interval = LiveDelayMs };
    private CancellationTokenSource? _background;
    private AiResponse<AnamnesisResult>? _liveResponse;
    private string _liveText = string.Empty;
    private string _ruleSummary = string.Empty;

    private void InitializeCopilot()
    {
        btnCopilot.Click += (_, _) => ShowCopilot();
        btnPreviewAi.Click += (_, _) => OpenPreview();
        btnAiNote.Click += (_, _) => AnalyzeNote();
        btnAiEpicrisis.Click += (_, _) => RunFromScreen(PostCareAsync);
        btnAiClose.Click += (_, _) => flyoutPanel.HidePopup();
        btnAiCancel.Click += (_, _) => _aiRequest?.Cancel();
        btnAiSummary.Click += (_, _) => _ = SummarizeAsync();
        btnAiParse.Click += (_, _) => _ = ParseAsync();
        btnAiRisk.Click += (_, _) => _ = AssessAsync();
        btnAiCare.Click += (_, _) => _ = PostCareAsync();
        btnAiApply.Click += (_, _) => _ = ApplyAsync();
        memoAiResult.Properties.ReadOnly = true;
        ClinoraTheme.Use(labelProvider.Appearance, ClinoraTheme.MetaStrong, ClinoraTheme.Primary);
        ClinoraTheme.Use(labelDisclaimer.Appearance, ClinoraTheme.Meta, ClinoraTheme.Muted);
        SetBusy(false);

        // While the doctor writes, a model reads the complaint and notes and offers a structured view.
        _liveTimer.Tick += (_, _) =>
        {
            _liveTimer.Stop();
            _ = RunLiveAsync();
        };
        txtComplaint.EditValueChanged += (_, _) => ScheduleLive();
        memoNotes.EditValueChanged += (_, _) => ScheduleLive();
    }

    /// <summary>True when a real model, not the rule engine, would answer.</summary>
    private bool RemoteAi => _ai.PreferredProvider != AiProviderKind.Offline;

    private bool AutoAiAllowed => RemoteAi && _preferences.AutomaticAi && _canEdit && btnCopilot.Enabled && !IsDisposed;

    private string LiveText => $"{txtComplaint.Text.Trim()}\n{memoNotes.Text.Trim()}".Trim();

    private void ScheduleLive()
    {
        if (_showing || !AutoAiAllowed)
        {
            return;
        }

        _liveTimer.Stop();
        _liveTimer.Start();
    }

    private async Task RunLiveAsync()
    {
        var text = LiveText;
        if (!AutoAiAllowed || text.Length < LiveMinLength || text == _liveText)
        {
            return;
        }

        // A request the doctor started, or one still running, goes first; try again after the next pause.
        if (_aiRequest is not null || _background is not null)
        {
            _liveTimer.Start();
            return;
        }

        _liveText = text;
        await RunBackgroundAsync(async token =>
        {
            ShowStrip("Canlı öneri hazırlanıyor…", _ruleSummary);
            var response = await _ai.SuggestFromNoteAsync(_treatmentId, text, token);
            var result = response.Result;
            if (!result.IsAssessed)
            {
                ShowStrip(PreviewTitle, _ruleSummary);
                return;
            }

            _liveResponse = response;
            var tests = string.Join(", ", result.RecommendedTests.Take(3).Select(t => t.Name));
            ShowStrip(
                $"Canlı öneri · {response.ProviderUsed}",
                $"{result.PreliminaryAssessment}" + (tests.Length == 0 ? string.Empty : $"  ·  Tetkik: {tests}"));
            btnPreviewAi.Text = LiveCaption;
        });
    }

    /// <summary>Work the doctor did not ask for: it never shows an error box and stops with the form.</summary>
    private async Task RunBackgroundAsync(Func<CancellationToken, Task> work)
    {
        using var background = new CancellationTokenSource(TimeSpan.FromSeconds(45));
        _background = background;
        try
        {
            await work(background.Token);
        }
        // Any failure only means no suggestion this time; the doctor can still ask from the panel.
        catch (Exception)
        {
            if (!IsDisposed)
            {
                ShowStrip(PreviewTitle, _ruleSummary);
            }
        }
        finally
        {
            _background = null;
        }
    }

    private void OpenPreview()
    {
        if (_liveResponse is { } live)
        {
            ShowCopilot();
            memoAiNote.Text = _liveText;
            // From here on the suggestion is a report the doctor has seen, so it is stored like any other.
            _ = RunAiAsync(async token =>
                PresentParse(await _ai.KeepSuggestionAsync(_treatmentId, _liveText, live, token)));
            return;
        }

        RunFromScreen(SummarizeAsync);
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

        // The drugs already prescribed on this record are what the doctor wants checked first.
        var items = checkedDrugs.Properties.Items.Cast<CheckedListBoxItem>().ToList();
        if (_detail is not null && items.All(i => i.CheckState != CheckState.Checked))
        {
            var prescribed = _detail.Prescriptions.SelectMany(p => p.Items).Select(i => i.MedicationId).ToHashSet();
            foreach (var item in items.Where(i => prescribed.Contains((Guid)i.Value)))
            {
                item.CheckState = CheckState.Checked;
            }
        }

        flyoutPanel.ShowPopup();
    }

    // The shortcuts on the record open the panel, so the answer is shown where it can be applied.
    private void RunFromScreen(Func<Task> request)
    {
        ShowCopilot();
        _ = request();
    }

    private void AnalyzeNote()
    {
        memoAiNote.Text = memoNotes.Text;
        ShowCopilot();
        if (string.IsNullOrWhiteSpace(memoAiNote.Text))
        {
            memoAiResult.Text = "Önce klinik notu yazın, sonra \"Notu Yapılandır\" düğmesine basın.";
            return;
        }

        _ = ParseAsync();
    }

    /// <summary>The strip under the allergy band. Reads only what is already stored.</summary>
    private async Task LoadPreviewAsync(CancellationToken cancellationToken)
    {
        var shown = btnCopilot.Enabled;
        var visibility = shown ? LayoutVisibility.Always : LayoutVisibility.Never;
        itemLabelPreview.Visibility = visibility;
        itemBtnPreviewAi.Visibility = visibility;
        layoutMainRoot.OptionsTableLayoutGroup.RowDefinitions[PreviewRow].Height = shown ? LogicalToDeviceUnits(42) : 1;
        if (!shown)
        {
            return;
        }

        var preview = await _ai.PreviewPatientAsync(_treatmentId, cancellationToken);
        // The title says honestly where the text came from: a model, or rules on this computer.
        PreviewTitle = preview switch
        {
            { Provider: null } => "Kural tabanlı ön bakış (yapay zekâ değil)",
            { Provider: AiProviderKind.Offline, CreatedAt: { } at } => $"Kural tabanlı özet · {ClinicTime.ToLocal(at):dd.MM.yyyy HH:mm}",
            { CreatedAt: { } at } => $"AI özeti · {Captions.Of(preview.Provider!.Value)} · {ClinicTime.ToLocal(at):dd.MM.yyyy HH:mm}",
            _ => "Ön bakış",
        };
        _ruleSummary = string.Join("  ·  ", preview.Summary.FollowUps.Take(2).Prepend(preview.Summary.Overview));
        ShowStrip(PreviewTitle, _ruleSummary);
        labelPreview.ToolTip = string.Join(
            Environment.NewLine,
            preview.Summary.Highlights.Concat(preview.Summary.FollowUps).Select(line => $"- {line}")
                .Prepend(preview.Summary.Overview));

        // A visit without a model summary gets one in the background, so the doctor does not have to ask.
        if (preview.Provider is null or AiProviderKind.Offline && AutoAiAllowed && _background is null)
        {
            _ = RunBackgroundAsync(async token =>
            {
                ShowStrip("AI özeti hazırlanıyor…", _ruleSummary);
                var response = await _ai.SummarizePatientAsync(_treatmentId, token);
                if (!response.IsOfflineFallback && !IsDisposed)
                {
                    _background = null;
                    await LoadPreviewAsync(token);
                }
                else if (!IsDisposed)
                {
                    ShowStrip(PreviewTitle, _ruleSummary);
                }
            });
        }
    }

    private string PreviewTitle { get; set; } = "Ön bakış";

    private void ShowStrip(string title, string body)
    {
        if (!IsDisposed)
        {
            labelPreview.Text = $"{title}: {body}";
        }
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

        // Reading aid only; the button records that the doctor saw it.
        Present(response, text.ToString(), null);
        await LoadPreviewAsync(token);
    });

    private Task ParseAsync() => RunAiAsync(async token =>
        PresentParse(await _ai.ParseClinicalNoteAsync(_treatmentId, memoAiNote.Text, token)));

    private void PresentParse(AiResponse<AnamnesisResult> response)
    {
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

        // A note the engine did not understand must never replace what the doctor typed.
        Present(response, text.ToString(), !result.IsAssessed ? null : () =>
        {
            // What the doctor already wrote is replaced only when the doctor agrees.
            var complaint = txtComplaint.Text.Trim();
            if (complaint.Length == 0
                || (complaint != result.ChiefComplaint && GridHelpers.Confirm(
                    this, $"Şikâyet alanındaki \"{complaint}\" metni \"{result.ChiefComplaint}\" ile değiştirilsin mi?")))
            {
                txtComplaint.Text = result.ChiefComplaint;
            }

            var summary = SourceLine(response) + Environment.NewLine + text.ToString().TrimEnd();
            memoNotes.Text = string.IsNullOrWhiteSpace(memoNotes.Text)
                ? summary
                : memoNotes.Text + Environment.NewLine + Environment.NewLine + summary;
            // What the doctor just applied is not sent back for another suggestion.
            _liveText = LiveText;
            _liveResponse = null;
            btnPreviewAi.Text = SummaryCaption;
        });
    }

    private Task AssessAsync() => RunAiAsync(async token =>
    {
        var drugs = checkedDrugs.Properties.Items.Cast<CheckedListBoxItem>()
            .Where(i => i.CheckState == CheckState.Checked)
            .Select(i => (Guid)i.Value)
            .ToList();
        var procedures = _detail?.Sessions.Select(s => s.ProcedureName).Distinct().ToList() ?? [];
        if (drugs.Count == 0 && procedures.Count == 0)
        {
            // Nothing to check is not the same as "no risk", so no report is created.
            memoAiResult.Text = "Risk kontrolü için önce en az bir ilaç seçin.";
            return;
        }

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

        // A risk assessment is information only; the button records the review.
        Present(response, text.ToString(), null);
        if (result.RequiresAcknowledgement)
        {
            alertControl.Show(this, "Kontrendikasyon uyarısı", result.Summary);
        }
    });

    private Task PostCareAsync() => RunAiAsync(async token =>
    {
        // The instructions are built from the saved diagnosis and prescriptions; saving is the doctor's call.
        if (_canEdit && HasUnsavedChanges && GridHelpers.Confirm(
                this,
                "Bakım talimatı kayıtlı tanı ve reçeteden hazırlanır. Ekrandaki değişiklikler önce kaydedilsin mi?"))
        {
            await SaveClinicalAsync(token);
            await RefreshAsync(token);
        }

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
            richEpicrisis.Document.AppendText(
                Environment.NewLine + Environment.NewLine + SourceLine(response) + Environment.NewLine + text);
            MarkChanged();
        });
    });

    /// <summary>Marks text that came from the assistant, so the record shows where it came from.</summary>
    private static string SourceLine<T>(AiResponse<T> response)
        => $"[{(response.IsOfflineFallback ? "Kural tabanlı öneri" : $"Yapay zekâ önerisi · {response.ProviderUsed}")} · {ClinicTime.ToLocal(DateTime.UtcNow):dd.MM.yyyy HH:mm} · hekim tarafından aktarıldı]";

    /// <param name="apply">Writes the suggestion into the record; null when there is only something to read.</param>
    private void Present<T>(AiResponse<T> response, string text, Action? apply)
    {
        // The doctor sees which engine replied; why another one was skipped stays in the tooltip
        // and in the report history, where it is technical detail rather than noise.
        var seconds = (response.LatencyMs / 1000.0).ToString("0.0", TurkishText.Culture);
        labelProvider.Text = response.IsOfflineFallback
            ? "Çevrimdışı Demo Motoru Aktif · kural tabanlı yanıt"
            : $"Yanıtlayan: {response.ProviderUsed} · {seconds} sn" + (response.FallbackTrail.Count > 0 ? " · yedek motor" : string.Empty);
        labelProvider.ToolTip = response.FallbackTrail.Count == 0 ? string.Empty : Ai.FallbackTexts.Readable(string.Join("; ", response.FallbackTrail));
        memoAiResult.Text = text;
        // The button says what it will really do: a closed record cannot be written to.
        _applySuggestion = _canEdit ? apply : null;
        _suggestionReport = response.ReportId;
        btnAiApply.Text = _applySuggestion is null ? ReviewCaption : TransferCaption;
        btnAiApply.Enabled = true;
    }

    private async Task ApplyAsync()
    {
        var report = _suggestionReport;
        _applySuggestion?.Invoke();
        ClearSuggestion();
        if (report is { } id)
        {
            await RunAiAsync(token => _reports.MarkReviewedAsync(id, token));
        }
    }

    private void ClearSuggestion()
    {
        _applySuggestion = null;
        _suggestionReport = null;
        btnAiApply.Enabled = false;
        btnAiApply.Text = TransferCaption;
    }

    private async Task RunAiAsync(Func<CancellationToken, Task> work)
    {
        if (_aiRequest is not null)
        {
            return;
        }

        // An earlier answer must not stay applicable once a new request has started.
        ClearSuggestion();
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
        // The shortcuts on the record cannot start a second request either.
        btnPreviewAi.Enabled = !busy;
        btnAiCancel.Enabled = busy;
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (HasUnsavedChanges && _canEdit && !DiscardsChanges
            && !GridHelpers.Confirm(this, "Kaydedilmemiş değişiklikler var. Kaydetmeden kapatılsın mı?"))
        {
            e.Cancel = true;
            return;
        }

        _aiRequest?.Cancel();
        _background?.Cancel();
        _liveTimer.Stop();
        _liveTimer.Dispose();
        flyoutPanel.HidePopup();
        base.OnFormClosing(e);
    }
}
