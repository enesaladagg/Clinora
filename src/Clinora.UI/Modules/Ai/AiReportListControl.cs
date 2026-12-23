using System.Text;
using Clinora.Business.Security;
using Clinora.Business.Services;
using Clinora.UI.Common;

namespace Clinora.UI.Modules.Ai;

/// <summary>History of AI analyses of a patient, with the fallback trail and doctor review.</summary>
public partial class AiReportListControl : BaseModuleControl
{
    private readonly IAiReportService _reports;

    public AiReportListControl(
        IAiReportService reports,
        IUserSessionContext session,
        ExceptionPresenter presenter)
    {
        _reports = reports;
        InitializeComponent();
        Attach(presenter);
        GridHelpers.TranslateCells(viewControl, searchPatientView);
        SetUpPatientPicker(isDoctor: session.Current?.DoctorId is not null);

        viewControl.Tag = "Raporları görmek için yukarıdan bir hasta seçin.";
        btnReview.Enabled = false;
        btnReview.Click += OnReview;
        // A doctor looks for their own patients first.
        chkMine.Checked = session.Current?.DoctorId is not null;
        chkMine.CheckedChanged += (_, _) => FilterPatients();
        chkWithReports.CheckedChanged += (_, _) => FilterPatients();
        searchPatient.EditValueChanged += (_, _) =>
        {
            // Rows of the previously chosen patient are cleared at once.
            viewControl.Tag = searchPatient.EditValue is Guid ? "Bu hastanın AI raporu yok." : "Raporları görmek için yukarıdan bir hasta seçin.";
            gridControl.DataSource = null;
            memoDetail.Text = string.Empty;
            btnReview.Enabled = false;
            Reload();
        };
        viewControl.FocusedRowObjectChanged += (_, _) => ShowDetail();
        // The demo data's hand-written examples must not look like answers of an engine.
        viewControl.CustomColumnDisplayText += (_, e) =>
        {
            var sample = e.ListSourceRowIndex >= 0
                && viewControl.GetListSourceRowCellValue(e.ListSourceRowIndex, nameof(AiReportDto.ModelId)) is string model
                && model == Entities.Clinical.AiAnalysisReport.SampleModelId;
            if (e.Column == colControlProvider && sample)
            {
                e.DisplayText = "Örnek veri";
            }
            else if (e.Column == colControlReviewedAt && e.Value is null)
            {
                e.DisplayText = sample ? "Örnek" : "Onay bekliyor";
            }
            else if (e.Column == colControlFallbackTrail)
            {
                e.DisplayText = FallbackTexts.Readable(e.Value as string);
            }
            else if (e.Column == colControlLatencyMs && e.Value is int latency)
            {
                e.DisplayText = $"{latency / 1000.0:0.0} sn";
            }
        };
    }

    /// <summary>Opens the history of one patient, for shortcuts from other screens.</summary>
    public void ShowPatient(Guid patientId) => searchPatient.EditValue = patientId;

    protected override async Task LoadDataAsync(CancellationToken cancellationToken)
    {
        await LoadPatientsAsync(cancellationToken);
        await LoadReportsAsync(cancellationToken);
    }

    private void SetUpPatientPicker(bool isDoctor)
    {
        searchPatient.Properties.ValueMember = nameof(AiPatientOption.Id);
        searchPatient.Properties.DisplayMember = nameof(AiPatientOption.FullName);
        searchPatient.Properties.PopupFormSize = new Size(980, 420);
        if (isDoctor)
        {
            var mine = searchPatientView.Columns.AddVisible(nameof(AiPatientOption.Mine), "Hastam");
            mine.Width = LogicalToDeviceUnits(90);
            mine.OptionsColumn.FixedWidth = true;
        }

        searchPatientView.Columns.AddVisible(nameof(AiPatientOption.FullName), "Ad Soyad").Width = 180;
        var protocol = searchPatientView.Columns.AddVisible(nameof(AiPatientOption.ProtocolNumber), "Protokol");
        protocol.Width = LogicalToDeviceUnits(100);
        protocol.OptionsColumn.FixedWidth = true;
        searchPatientView.Columns.AddVisible(nameof(AiPatientOption.Records), "AI kaydı").Width = 150;
        searchPatientView.Columns.AddVisible(nameof(AiPatientOption.LastReportAt), "Son analiz").Width = 120;
        searchPatientView.Columns.AddVisible(nameof(AiPatientOption.HighestSeverity), "En yüksek risk").Width = 100;
        searchPatientView.RowStyle += OnPatientRowStyle;

        // Only a doctor has patients of their own.
        itemChkMine.Visibility = isDoctor
            ? DevExpress.XtraLayout.Utils.LayoutVisibility.Always
            : DevExpress.XtraLayout.Utils.LayoutVisibility.Never;
    }

    private void OnPatientRowStyle(object sender, DevExpress.XtraGrid.Views.Grid.RowStyleEventArgs e)
    {
        if (searchPatientView.GetRow(e.RowHandle) is AiPatientOption { IsMine: true })
        {
            e.Appearance.FontStyleDelta = FontStyle.Bold;
        }
    }

    private void FilterPatients()
    {
        var filters = new List<string>();
        if (chkMine.Checked)
        {
            filters.Add($"[{nameof(AiPatientOption.IsMine)}] = True");
        }

        if (chkWithReports.Checked)
        {
            filters.Add($"[{nameof(AiPatientOption.ReportCount)}] > 0");
        }

        searchPatientView.ActiveFilterString = string.Join(" And ", filters);
    }

    private async Task LoadPatientsAsync(CancellationToken cancellationToken)
    {
        searchPatient.Properties.DataSource = (await _reports.ListPatientsAsync(cancellationToken)).ToList();
        FilterPatients();
    }

    private async Task LoadReportsAsync(CancellationToken cancellationToken)
    {
        if (searchPatient.EditValue is Guid patientId)
        {
            gridControl.DataSource = (await _reports.ListAsync(patientId, cancellationToken)).ToList();
            ShowDetail();
        }
    }

    private void OnReview(object? sender, EventArgs e)
    {
        if (viewControl.Focused<AiReportDto>() is { ReviewedAt: null } report)
        {
            Execute(async cancellationToken =>
            {
                await _reports.MarkReviewedAsync(report.Id, cancellationToken);
                await LoadDataAsync(cancellationToken);
            });
        }
    }

    private void ShowDetail()
    {
        var report = viewControl.Focused<AiReportDto>();
        memoDetail.Text = report is null ? string.Empty : Describe(report);
        btnReview.Enabled = report?.CanReview == true;
    }

    private static string Describe(AiReportDto report)
    {
        var text = new StringBuilder();
        if (report.Anamnesis is { } anamnesis)
        {
            text.AppendLine($"Şikâyet: {anamnesis.ChiefComplaint}")
                .AppendLine($"Bulgular: {string.Join("; ", anamnesis.ObjectiveFindings)}")
                .AppendLine($"Ön değerlendirme: {anamnesis.PreliminaryAssessment}")
                .AppendLine("Önerilen tetkikler:");
            foreach (var test in anamnesis.RecommendedTests)
            {
                text.AppendLine(string.IsNullOrWhiteSpace(test.Rationale) ? $"- {test.Name}" : $"- {test.Name}: {test.Rationale}");
            }
        }

        if (report.Risk is { } risk)
        {
            text.AppendLine(risk.Summary);
            foreach (var finding in risk.Findings)
            {
                text.AppendLine($"[{Captions.Of(finding.Severity)}] ({Captions.Of(finding.Source)}) {finding.Subject} / {finding.ConflictsWith}: {finding.Explanation}");
                if (!string.IsNullOrWhiteSpace(finding.Recommendation))
                {
                    text.AppendLine($"    Öneri: {finding.Recommendation}");
                }
            }
        }

        if (report.PostCare is { } care)
        {
            text.AppendLine(care.Summary);
            foreach (var instruction in care.Instructions)
            {
                text.AppendLine($"- {instruction}");
            }

            text.AppendLine($"Uyarı belirtileri: {string.Join(", ", care.WarningSigns)}");
            foreach (var step in care.FollowUpTimeline)
            {
                text.AppendLine($"{step.DayOffset}. gün: {step.Action}");
            }
        }

        if (report.Summary is { } summary)
        {
            text.AppendLine(summary.Overview);
            foreach (var highlight in summary.Highlights)
            {
                text.AppendLine($"- {highlight}");
            }

            if (summary.FollowUps.Count > 0)
            {
                text.AppendLine($"Bakılacaklar: {string.Join("; ", summary.FollowUps)}");
            }
        }

        return text.ToString();
    }
}
