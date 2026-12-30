using System.ComponentModel;
using Clinora.Business.Dtos;
using Clinora.Business.Security;
using Clinora.Business.Services;
using Clinora.Entities.Common;
using Clinora.Entities.Enums;
using Clinora.Entities.Json;
using Clinora.UI.Bootstrap;
using Clinora.UI.Common;
using DevExpress.Utils;
using DevExpress.XtraCharts;
using DevExpress.XtraEditors;
using DevExpress.XtraLayout.Utils;

namespace Clinora.UI.Modules.Treatments;

/// <summary>Examination and therapy process of one record, with the AI copilot panel.</summary>
public partial class TreatmentForm : BaseEditForm
{
    private readonly ITreatmentService _treatments;
    private readonly IUserSessionContext _session;
    private readonly IDialogFactory _dialogs;
    private readonly UserPreferences _preferences;
    private readonly BindingList<FindingRow> _findingRows = [];
    private readonly Guid _treatmentId;
    private TreatmentDetail? _detail;
    private bool _canEdit;
    private bool _showing;
    private bool _changed;

    public TreatmentForm(
        ITreatmentService treatments,
        IAIAnalysisService ai,
        IAiReportService reports,
        IMedicationService medications,
        IUserSessionContext session,
        ILabService laboratory,
        IImagingService imaging,
        IDialogFactory dialogs,
        UserPreferences preferences,
        ExceptionPresenter presenter,
        TreatmentTarget target)
    {
        _preferences = preferences;
        _treatments = treatments;
        _ai = ai;
        _reports = reports;
        _medications = medications;
        _session = session;
        _laboratory = laboratory;
        _imaging = imaging;
        _dialogs = dialogs;
        _presenter = presenter;
        _treatmentId = target.TreatmentId;
        InitializeComponent();
        Attach(presenter);

        GridHelpers.TranslateCells(viewSessions, viewPrescriptions);
        GridHelpers.PromptForNewRows(viewFindings);
        gridFindings.DataSource = _findingRows;

        btnSave.Click += (_, _) => Act(_ => Task.CompletedTask, "Değişiklikler kaydedildi");
        btnStart.Click += (_, _) => Act(t => _treatments.StartAsync(_treatmentId, t));
        btnSuspend.Click += (_, _) => ActWithReason("Tedaviyi askıya al", (r, t) => _treatments.SuspendAsync(_treatmentId, r, t));
        btnResume.Click += (_, _) => Act(t => _treatments.ResumeAsync(_treatmentId, t));
        btnComplete.Click += (_, _) =>
        {
            if (GridHelpers.Confirm(this, "Kayıt tamamlansın mı? Tamamlanan kayıt değiştirilemez."))
            {
                Act(t => _treatments.CompleteAsync(_treatmentId, t));
            }
        };
        btnCancelRecord.Click += (_, _) => ActWithReason("Kaydı iptal et", (r, t) => _treatments.CancelAsync(_treatmentId, r, t));
        btnClose.Click += (_, _) => Close();

        btnSchedule.Click += (_, _) => OpenChild(() => _dialogs.Create<SessionForm>(new PlanTarget(_treatmentId)));
        btnSessionDone.Click += OnSessionDone;
        btnSessionMissed.Click += (_, _) => ForSession(s =>
        {
            if (GridHelpers.Confirm(this, $"{s.SequenceNo}. seans gelinmedi olarak işaretlensin mi?"))
            {
                Act(t => _treatments.MarkSessionMissedAsync(_treatmentId, s.Id, t));
            }
        });
        btnSessionCancel.Click += (_, _) => ForSession(s =>
            ActWithReason("Seansı iptal et", (r, t) => _treatments.CancelSessionAsync(_treatmentId, s.Id, r, t)));
        btnSessionCount.Click += (_, _) => ChangeSessionCount();
        viewSessions.FocusedRowObjectChanged += (_, _) => UpdateSessionButtons();
        // The list is laid out only when its tab opens, so the chosen session is brought into view then.
        tabs.SelectedPageChanged += (_, e) =>
        {
            if (e.Page == pageSessions)
            {
                BeginInvoke(() => viewSessions.ShowFrom(viewSessions.GetVisibleIndex(viewSessions.FocusedRowHandle) - 2));
            }
        };

        // The follow-up date becomes a real appointment in one step.
        dateFollowUp.Properties.Buttons.Add(new DevExpress.XtraEditors.Controls.EditorButton(
            DevExpress.XtraEditors.Controls.ButtonPredefines.Glyph) { Caption = "Randevu ver", Tag = FollowUpButton, ToolTip = "Bu tarihe kontrol randevusu ver" });
        dateFollowUp.Properties.Buttons.Add(new DevExpress.XtraEditors.Controls.EditorButton(
            DevExpress.XtraEditors.Controls.ButtonPredefines.Glyph) { Caption = "Yönlendir", Tag = ReferralButton, ToolTip = "Hastaya başka bir hekimden randevu ver" });
        dateFollowUp.ButtonClick += (_, e) =>
        {
            if (Equals(e.Button.Tag, FollowUpButton))
            {
                BookFollowUp();
            }
            else if (Equals(e.Button.Tag, ReferralButton))
            {
                Refer();
            }
        };
        btnPrescribe.Click += (_, _) => OpenChild(() => _dialogs.Create<PrescriptionForm>(new TreatmentTarget(_treatmentId)));
        btnDraft.Click += (_, _) => DraftEpicrisis();
        btnPrescriptionPdf.Click += (_, _) => SavePrescriptionPdf();
        btnEpicrisisPdf.Click += (_, _) => SaveEpicrisisPdf();

        richEpicrisis.Unit = DevExpress.Office.DocumentUnit.Centimeter;
        InitializeLaboratory();
        InitializeImaging();
        if (target.ShowImaging)
        {
            tabs.SelectedTabPage = pageImaging;
        }

        if (target.ShowLaboratory)
        {
            tabs.SelectedTabPage = pageLaboratory;
        }

        InitializeCopilot();
        TrackChanges();
        StyleClosingActions();
    }

    /// <summary>Finishing and cancelling a record cannot be undone; they must not look alike.</summary>
    private void StyleClosingActions()
    {
        Tint(btnComplete, ClinoraTheme.Emerald);
        Tint(btnCancelRecord, ClinoraTheme.Coral);
        // A gap, so that neither is clicked while aiming for the other.
        var padding = itemBtnCancelRecord.Padding;
        itemBtnCancelRecord.Padding = new DevExpress.XtraLayout.Utils.Padding(
            padding.Left + LogicalToDeviceUnits(22), padding.Right, padding.Top, padding.Bottom);

        // The step circles are a reminder of where the record stands, not the main content.
        stepProgress.ItemOptions.Indicator.Width = LogicalToDeviceUnits(18);

        // Coloured only while it can be clicked: a forced colour would hide the disabled look.
        static void Tint(SimpleButton button, Color color)
        {
            void Apply()
            {
                button.Appearance.ForeColor = button.Enabled ? color : Color.Empty;
                button.Appearance.FontStyleDelta = button.Enabled ? FontStyle.Bold : FontStyle.Regular;
                button.Appearance.Options.UseForeColor = button.Enabled;
            }

            button.EnabledChanged += (_, _) => Apply();
            Apply();
        }
    }

    /// <summary>Remembers that something was typed, so that closing does not silently lose it.</summary>
    private void TrackChanges()
    {
        BaseEdit[] editors =
        [
            txtComplaint, txtDiagnosisCode, txtDiagnosisName, memoNotes, dateFollowUp, spinSystolic, spinDiastolic,
            spinPulse, spinTemperature, spinSaturation, spinWeight, spinHeight, spinPain, txtEcg, spinEf,
        ];
        foreach (var editor in editors)
        {
            editor.EditValueChanged += (_, _) => MarkChanged();
        }

        _findingRows.ListChanged += (_, _) => MarkChanged();
        // The rich editor is not tracked by event: it raises ContentChanged late, after loading.
        // Typing is covered by its Modified flag, code that writes into it calls MarkChanged.
    }

    private bool HasUnsavedChanges => _changed || richEpicrisis.Modified;

    private void MarkChanged()
    {
        if (!_showing)
        {
            _changed = true;
        }
    }

    protected override async Task LoadDataAsync(CancellationToken cancellationToken)
    {
        await LoadCopilotAsync(cancellationToken);
        await RefreshAsync(cancellationToken);
        await LoadPreviewAsync(cancellationToken);
    }

    // The record has its own heading with the patient, the doctor and the state.
    protected override bool HasHeader => false;

    private async Task RefreshAsync(CancellationToken cancellationToken)
    {
        _detail = await _treatments.GetAsync(_treatmentId, cancellationToken);
        var laboratory = await _laboratory.ListForPatientOfAsync(_treatmentId, cancellationToken);
        var imaging = await _imaging.ListForPatientOfAsync(_treatmentId, cancellationToken);
        _showing = true;
        try
        {
            Show(_detail);
            ShowLaboratory(laboratory);
            ShowImaging(imaging);
            _changed = false;
            richEpicrisis.Modified = false;
        }
        finally
        {
            _showing = false;
        }
    }

    private void Show(TreatmentDetail detail)
    {
        var owner = _session.Has(Permission.EditClinical) && _session.Current?.DoctorId == detail.DoctorId;
        _canEdit = owner && !detail.Abilities.IsClosed;
        // Appointments come out of the own examination; a colleague's record is only read.
        foreach (DevExpress.XtraEditors.Controls.EditorButton button in dateFollowUp.Properties.Buttons)
        {
            button.Visible = button.Tag is null || owner;
        }

        Text = $"{detail.RecordType} - {detail.PatientName}";
        // The patient comes first; the rest of the line is context.
        labelHeader.AllowHtmlString = true;
        var context = $"{detail.DoctorName}  ·  {detail.RecordType}  ·  Durum: <b>{Captions.Of(detail.Status)}</b>  ·  İlerleme: %{detail.Progress}"
            + (detail.StatusReason is null ? string.Empty : $"  ·  {detail.StatusReason.Replace("<", "&lt;")}");
        labelHeader.Text = $"<size=+3><b>{detail.PatientName.Replace("<", "&lt;")}</b></size>     <color={ClinoraTheme.Hex(ClinoraTheme.Muted)}>{context}</color>";

        ShowProfile(detail.Profile);
        ShowSteps(detail);
        ShowExamination(detail);
        ShowSessions(detail);
        gridPrescriptions.DataSource = detail.Prescriptions
            .Select(p => new PrescriptionLine(
                p.PrescriptionNumber, p.IssuedAt,
                string.Join(", ", p.Items.Select(i => $"{i.MedicationName} ({i.Frequency}, {i.DurationDays} gün)")),
                p.RiskAcknowledgementReason))
            .ToList();

        if (string.IsNullOrEmpty(detail.EpicrisisRtf))
        {
            richEpicrisis.Text = string.Empty;
        }
        else
        {
            richEpicrisis.RtfText = detail.EpicrisisRtf;
        }

        ApplyPermissions(detail, owner);
    }

    /// <summary>Always visible strip, so allergies are seen before anything is prescribed.</summary>
    private void ShowProfile(MedicalProfile profile)
    {
        PatientStrip.Show(labelProfile, profile);

        // Without a fixed height the layout keeps the strip one line tall and cuts long profiles off.
        var height = LogicalToDeviceUnits(40);
        itemLabelProfile.SizeConstraintsType = DevExpress.XtraLayout.SizeConstraintsType.Custom;
        itemLabelProfile.MaxSize = new Size(0, height);
        itemLabelProfile.MinSize = new Size(1, height);
    }

    private void ShowSteps(TreatmentDetail detail)
    {
        stepProgress.Items.Clear();
        foreach (var step in detail.Steps)
        {
            var item = new StepProgressBarItem();
            item.ContentBlock2.Caption = detail.IsTherapyPlan && detail.Steps.Count > 8
                ? step.Title.Split(' ')[0]
                : step.Title;
            // For session plans only finished sessions are filled, so the circles can be counted.
            item.State = step.State == Entities.Clinical.ProcessStepState.Completed
                || (!detail.IsTherapyPlan && step.State == Entities.Clinical.ProcessStepState.Active)
                ? StepProgressBarItemState.Active
                : StepProgressBarItemState.Inactive;
            stepProgress.Items.Add(item);
        }
    }

    private void ShowExamination(TreatmentDetail detail)
    {
        txtComplaint.Text = detail.ChiefComplaint;
        txtDiagnosisCode.Text = detail.DiagnosisCode;
        txtDiagnosisName.Text = detail.DiagnosisName;
        memoNotes.Text = detail.ClinicalNotes;
        dateFollowUp.EditValue = detail.FollowUpDate?.ToDateTime(TimeOnly.MinValue);
        itemDateFollowUp.Visibility = detail.IsTherapyPlan ? LayoutVisibility.Never : LayoutVisibility.Always;

        var vitals = detail.Findings?.Vitals;
        spinSystolic.EditValue = vitals?.Systolic;
        spinDiastolic.EditValue = vitals?.Diastolic;
        spinPulse.EditValue = vitals?.Pulse;
        spinTemperature.EditValue = vitals?.TemperatureC;
        spinSaturation.EditValue = vitals?.OxygenSaturation;
        spinWeight.EditValue = vitals?.WeightKg;
        spinHeight.EditValue = vitals?.HeightCm;
        spinPain.EditValue = detail.Findings?.Physiotherapy?.PainScore;
        txtEcg.Text = detail.Findings?.Cardiology?.EcgRhythm;
        spinEf.EditValue = detail.Findings?.Cardiology?.EjectionFraction;

        var physiotherapy = Visible(detail.Specialty == ExaminationSpecialty.Physiotherapy);
        var cardiology = Visible(detail.Specialty == ExaminationSpecialty.Cardiology);
        itemSpinPain.Visibility = physiotherapy;
        itemTxtEcg.Visibility = cardiology;
        itemSpinEf.Visibility = cardiology;

        _findingRows.Clear();
        foreach (var finding in detail.Findings?.Items ?? [])
        {
            _findingRows.Add(new FindingRow
            {
                Code = finding.Code,
                Label = finding.Label,
                Value = finding.Value,
                Unit = finding.Unit,
                IsAbnormal = finding.IsAbnormal,
            });
        }

        static LayoutVisibility Visible(bool visible) => visible ? LayoutVisibility.Always : LayoutVisibility.Never;
    }

    private bool _sessionWork;

    /// <summary>Keeps the chosen session across a refresh while it is open; otherwise the next one to do is chosen.</summary>
    private void FillSessions(TreatmentDetail detail)
    {
        var chosen = viewSessions.Focused<SessionDto>()?.Id;
        var sessions = detail.Sessions.ToList();
        gridSessions.DataSource = sessions;
        var row = sessions.FindIndex(s => s.Id == chosen && s.Status == SessionStatus.Planned);
        if (row < 0)
        {
            row = sessions.FindIndex(s => s.Status == SessionStatus.Planned);
        }

        if (row >= 0)
        {
            viewSessions.FocusedRowHandle = viewSessions.GetRowHandle(row);
        }
    }

    /// <summary>Only a planned session can get a result; a finished one offers no buttons that would be refused.</summary>
    private void UpdateSessionButtons()
    {
        var session = viewSessions.Focused<SessionDto>();
        var planned = session?.Status == SessionStatus.Planned;
        // A session of another day has no result yet, and nobody has missed an hour that is still to come.
        btnSessionDone.Enabled = _sessionWork && planned && ClinicTime.ToLocal(session!.PlannedAt).Date <= DateTime.Today;
        btnSessionMissed.Enabled = _sessionWork && planned && session!.PlannedAt <= DateTime.UtcNow;
        btnSessionCancel.Enabled = _canEdit && planned;
    }

    private void ShowSessions(TreatmentDetail detail)
    {
        pageSessions.PageVisible = detail.IsTherapyPlan;
        FillSessions(detail);

        chartPain.Series.Clear();
        chartPain.Titles.Clear();
        chartPain.Titles.Add(new ChartTitle
        {
            Text = "Ağrı skoru (0: ağrı yok, 10: en şiddetli)",
            Font = ClinoraTheme.MetaStrong,
            TextColor = ClinoraTheme.Ink,
            Alignment = StringAlignment.Near,
            EnableAntialiasing = DefaultBoolean.True,
        });
        chartPain.EmptyChartText.Text = "Henüz ağrı skoru girilmedi";
        chartPain.EmptyChartText.TextColor = ClinoraTheme.Muted;
        chartPain.EmptyChartText.Font = ClinoraTheme.Body;
        var series = new Series("Ağrı skoru", ViewType.Line);
        foreach (var session in detail.Sessions.Where(s => s.PainScore is not null))
        {
            series.Points.Add(new SeriesPoint($"{session.SequenceNo}. seans", session.PainScore!.Value));
        }

        series.View.Color = ClinoraTheme.Primary;
        // Without markers a single score would draw nothing.
        ((LineSeriesView)series.View).MarkerVisibility = DefaultBoolean.True;
        if (series.Points.Count > 0)
        {
            chartPain.Series.Add(series);
        }

        chartPain.Legend.Visibility = DefaultBoolean.False;
        chartPain.BorderOptions.Visibility = DefaultBoolean.False;
        if (chartPain.Diagram is XYDiagram diagram)
        {
            // The score always runs from 0 to 10, so a small change does not look dramatic.
            diagram.AxisY.WholeRange.SetMinMaxValues(0, 10);
            diagram.AxisY.VisualRange.SetMinMaxValues(0, 10);
            diagram.AxisY.WholeRange.SideMarginsValue = 0;
            diagram.AxisY.VisualRange.SideMarginsValue = 0;
            diagram.AxisY.NumericScaleOptions.AutoGrid = false;
            diagram.AxisY.NumericScaleOptions.GridSpacing = 2;
            diagram.AxisY.GridLines.Color = ClinoraTheme.Gridline;
            diagram.AxisX.Label.Font = diagram.AxisY.Label.Font = ClinoraTheme.Meta;
            diagram.AxisX.Label.TextColor = diagram.AxisY.Label.TextColor = ClinoraTheme.Muted;
            diagram.DefaultPane.BorderVisible = false;
            // The chart hides its axes by itself when it is small; the dates and scores must stay readable.
            diagram.AxisX.Visibility = diagram.AxisY.Visibility = DefaultBoolean.True;
        }
    }

    private void ApplyPermissions(TreatmentDetail detail, bool owner)
    {
        // The lifecycle state decides what is possible; the screen only adds who may do it.
        var abilities = detail.Abilities;
        bool Can(TreatmentAction action) => _canEdit && abilities.Actions.Contains(action);
        var inProgress = _canEdit && abilities.AllowsClinicalWork;
        btnSave.Enabled = _canEdit;
        // Steps that make no sense in the current state are left out instead of greyed out.
        ArrangeSteps(
            (itemBtnStart, 100, Can(TreatmentAction.Start)),
            (itemBtnSuspend, 110, Can(TreatmentAction.Suspend)),
            (itemBtnResume, 100, Can(TreatmentAction.Resume)),
            (itemBtnComplete, 110, true),
            (itemBtnCancelRecord, 166, true));
        btnComplete.Enabled = Can(TreatmentAction.Complete);
        btnCancelRecord.Enabled = Can(TreatmentAction.Cancel);
        btnSchedule.Enabled = _canEdit && abilities.AllowsScheduling;
        _sessionWork = inProgress;
        UpdateSessionButtons();
        btnSessionCount.Enabled = _canEdit && detail.IsTherapyPlan;
        btnPrescribe.Enabled = inProgress;
        _canOrderTests = inProgress;
        btnDraft.Enabled = _canEdit;
        btnCopilot.Enabled = owner && _session.Has(Permission.UseAi);
        btnAiApply.Enabled = false;
        btnAiNote.Enabled = _canEdit && btnCopilot.Enabled;
        btnAiEpicrisis.Enabled = _canEdit && btnCopilot.Enabled;

        var readOnly = _canEdit ? DefaultBoolean.Default : DefaultBoolean.True;
        pageExaminationLayout.OptionsView.IsReadOnly = readOnly;
        pageFindingsLayout.OptionsView.IsReadOnly = readOnly;
        viewFindings.OptionsBehavior.Editable = _canEdit;
        richEpicrisis.ReadOnly = !_canEdit;
    }

    /// <summary>Closes the gaps of hidden steps, so the row always reads from left to right.</summary>
    private void ArrangeSteps(params (DevExpress.XtraLayout.LayoutControlItem Item, int Width, bool Offered)[] steps)
    {
        var columns = layoutMainRoot.OptionsTableLayoutGroup.ColumnDefinitions;
        layoutMain.BeginUpdate();
        // Column 0 is Save; hidden steps take the last places, in front of the stretching column.
        var column = 1;
        foreach (var (item, width, offered) in steps.OrderByDescending(s => s.Offered))
        {
            item.Visibility = offered
                ? DevExpress.XtraLayout.Utils.LayoutVisibility.Always
                : DevExpress.XtraLayout.Utils.LayoutVisibility.Never;
            item.OptionsTableLayoutItem.ColumnIndex = column;
            columns[column].Width = LogicalToDeviceUnits(width);
            column++;
        }

        layoutMain.EndUpdate();
        btnStart.Enabled = steps[0].Offered;
        btnSuspend.Enabled = steps[1].Offered;
        btnResume.Enabled = steps[2].Offered;
    }

    private ClinicalDataModel Collect(TreatmentDetail detail) => new()
    {
        TreatmentId = _treatmentId,
        ChiefComplaint = txtComplaint.Text,
        ClinicalNotes = memoNotes.Text,
        DiagnosisCode = txtDiagnosisCode.Text.Trim().ToUpperInvariant(),
        DiagnosisName = txtDiagnosisName.Text,
        EpicrisisRtf = string.IsNullOrWhiteSpace(richEpicrisis.Text) ? null : richEpicrisis.RtfText,
        Findings = CollectFindings(detail),
        FollowUpDate = dateFollowUp.EditValue is DateTime date ? DateOnly.FromDateTime(date) : null,
        Version = detail.Version,
    };

    /// <summary>Updates the loaded document so that sections without editors are preserved.</summary>
    private ExaminationFindings? CollectFindings(TreatmentDetail detail)
    {
        viewFindings.Commit();
        var findings = detail.Findings ?? new ExaminationFindings { Specialty = detail.Specialty };

        int? systolic = Whole(spinSystolic), diastolic = Whole(spinDiastolic), pulse = Whole(spinPulse);
        int? saturation = Whole(spinSaturation), height = Whole(spinHeight), pain = Whole(spinPain), ef = Whole(spinEf);
        var temperature = Number(spinTemperature);
        var weight = Number(spinWeight);
        var hasVitals = systolic is not null || diastolic is not null || pulse is not null || saturation is not null
            || height is not null || temperature is not null || weight is not null;

        findings.Vitals = hasVitals
            ? new VitalSigns
            {
                MeasuredAt = findings.Vitals?.MeasuredAt ?? DateTime.UtcNow,
                Systolic = systolic,
                Diastolic = diastolic,
                Pulse = pulse,
                OxygenSaturation = saturation,
                HeightCm = height,
                TemperatureC = temperature,
                WeightKg = weight,
            }
            : null;

        if (pain is not null)
        {
            findings.Physiotherapy ??= new PhysiotherapyFindings();
            findings.Physiotherapy.PainScore = pain.Value;
        }

        if (!string.IsNullOrWhiteSpace(txtEcg.Text) || ef is not null)
        {
            findings.Cardiology ??= new CardiologyFindings { EcgPerformed = true };
            findings.Cardiology.EcgRhythm = txtEcg.Text;
            findings.Cardiology.EjectionFraction = ef;
        }

        findings.Items = _findingRows
            .Where(r => !string.IsNullOrWhiteSpace(r.Label))
            .Select(r => new FindingItem
            {
                Code = r.Code ?? "SERBEST",
                Label = r.Label!,
                Value = r.Value ?? string.Empty,
                Unit = r.Unit,
                IsAbnormal = r.IsAbnormal,
            })
            .ToList();

        var empty = findings.Vitals is null && findings.Items.Count == 0 && findings.Physiotherapy is null
            && findings.Cardiology is null && findings.Dental is null;
        return empty ? null : findings;

        static int? Whole(BaseEdit edit) => edit.EditValue is null ? null : Convert.ToInt32(edit.EditValue);
        static decimal? Number(BaseEdit edit) => edit.EditValue is null ? null : Convert.ToDecimal(edit.EditValue);
    }

    private async Task SaveClinicalAsync(CancellationToken cancellationToken)
    {
        if (_canEdit && _detail is not null)
        {
            await _treatments.SaveClinicalDataAsync(Collect(_detail), cancellationToken);
        }
    }

    /// <summary>Saves what was typed, applies the action and shows the fresh record.</summary>
    private void Act(Func<CancellationToken, Task> action, string? done = null)
        => Execute(async cancellationToken =>
        {
            await SaveClinicalAsync(cancellationToken);
            try
            {
                await action(cancellationToken);
            }
            finally
            {
                // Reloaded even after a rejected action: the save above changed the row version.
                await RefreshAsync(cancellationToken);
            }

            if (done is not null)
            {
                Toast.Success(this, done);
            }
        });

    private void ActWithReason(string title, Func<string, CancellationToken, Task> action)
    {
        if (Prompts.AskReason(this, title) is { } reason)
        {
            Act(token => action(reason, token));
        }
    }

    /// <summary>Opens a dialog after saving, then reloads.</summary>
    private void OpenChild(Func<Form> create)
        => Execute(async cancellationToken =>
        {
            await SaveClinicalAsync(cancellationToken);
            await RefreshAsync(cancellationToken);

            // Posted so that the wait overlay is closed before the dialog opens.
            BeginInvoke(() =>
            {
                using var dialog = create();
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    Execute(RefreshAsync);
                }
            });
        });

    private void ForSession(Action<SessionDto> action)
    {
        if (viewSessions.Focused<SessionDto>() is { } session)
        {
            action(session);
        }
    }

    private const string FollowUpButton = "follow-up";
    private const string ReferralButton = "referral";

    private void BookFollowUp()
    {
        if (_detail is null)
        {
            return;
        }

        var day = dateFollowUp.EditValue is DateTime date ? date.Date : DateTime.Today.AddDays(7);
        using var form = _dialogs.Create<Scheduling.AppointmentEditForm>(new Scheduling.AppointmentDraft(
            null, _detail.DoctorId, day.AddHours(9), _detail.PatientId, AppointmentType.FollowUp));
        if (form.ShowDialog(this) == DialogResult.OK)
        {
            Toast.Success(this, "Kontrol randevusu verildi");
        }
    }

    /// <summary>Sends the patient to a colleague; only the free times of that doctor are shown.</summary>
    private void Refer()
    {
        if (_detail is null)
        {
            return;
        }

        using var form = _dialogs.Create<Scheduling.AppointmentEditForm>(new Scheduling.AppointmentDraft(
            null, null, null, _detail.PatientId, AppointmentType.Consultation, Referral: true));
        form.ShowDialog(this);
    }

    /// <summary>Ends a plan early or adds sessions; the plan itself refuses fewer than already booked.</summary>
    private void ChangeSessionCount()
    {
        if (_detail is null)
        {
            return;
        }

        var answer = XtraInputBox.Show(
            this,
            $"Planlanan seans sayısı şu an {_detail.Steps.Count}. Planı erken bitirmek için yapılan seans sayısını girin.",
            "Seans sayısı",
            _detail.Steps.Count.ToString(System.Globalization.CultureInfo.CurrentCulture));
        if (answer is null)
        {
            return;
        }

        if (!int.TryParse(answer.Trim(), out var count))
        {
            Toast.Warn(this, "Seans sayısı değişmedi", "Yalnızca rakam girin.");
            return;
        }

        Act(t => _treatments.ChangeSessionCountAsync(_treatmentId, count, t));
    }

    private void OnSessionDone(object? sender, EventArgs e)
        => ForSession(session => OpenChild(
            () => _dialogs.Create<SessionResultForm>(new SessionTarget(_treatmentId, session.Id))));

    private void DraftEpicrisis()
    {
        if (_detail is null || (!string.IsNullOrWhiteSpace(richEpicrisis.Text)
            && !GridHelpers.Confirm(this, "Mevcut epikriz metni taslakla değiştirilsin mi?")))
        {
            return;
        }

        var prescriptions = _detail.Prescriptions
            .SelectMany(p => p.Items)
            .Select(i => $"- {i.MedicationName}, {i.Frequency}, {i.DurationDays} gün")
            .ToArray();
        richEpicrisis.Text = string.Join(Environment.NewLine,
        [
            $"Şikâyet: {txtComplaint.Text}",
            $"Tanı: {txtDiagnosisCode.Text} {txtDiagnosisName.Text}",
            $"Klinik not: {memoNotes.Text}",
            .. prescriptions.Length == 0 ? Array.Empty<string>() : [string.Empty, "Reçete:", .. prescriptions],
        ]);
        MarkChanged();
    }

    private void SavePrescriptionPdf()
    {
        var line = viewPrescriptions.Focused<PrescriptionLine>();
        var prescription = _detail?.Prescriptions.FirstOrDefault(p => p.PrescriptionNumber == line?.PrescriptionNumber);
        if (_detail is null || prescription is null)
        {
            Toast.Info(this, "Reçete seçilmedi", "Önce listeden bir reçete seçin.");
            return;
        }

        var detail = _detail;
        SaveDocument($"Recete-{prescription.PrescriptionNumber}", path => ClinicalDocuments.WritePrescriptionAsync(detail, prescription, path));
    }

    private void SaveEpicrisisPdf()
    {
        if (_detail is null || string.IsNullOrWhiteSpace(richEpicrisis.Text))
        {
            Toast.Info(this, "Epikriz boş", "Önce metni yazın veya taslak oluşturun.");
            return;
        }

        // What is on screen is exported, saved or not.
        var detail = _detail;
        var text = richEpicrisis.Text.Trim();
        // The protocol number instead of the name: a file name is seen by more people than the file.
        SaveDocument(
            $"Epikriz-{detail.Document.ProtocolNumber}-{DateTime.Today:yyyy-MM-dd}",
            path => ClinicalDocuments.WriteEpicrisisAsync(detail, text, path));
    }

    private void SaveDocument(string name, Func<string, Task> write)
    {
        if (ClinicalDocuments.AskPath(this, name) is not { } path)
        {
            return;
        }

        Execute(_ => ClinicalDocuments.SaveAsync(this, path, write));
    }

    private sealed record PrescriptionLine(string PrescriptionNumber, DateTime IssuedAt, string Medications, string? RiskReason);

    private sealed class FindingRow
    {
        public string? Code { get; set; }

        public string? Label { get; set; }

        public string? Value { get; set; }

        public string? Unit { get; set; }

        public bool IsAbnormal { get; set; }
    }
}
