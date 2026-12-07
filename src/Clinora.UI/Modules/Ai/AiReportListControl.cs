using System.Text;
using Clinora.Business.Dtos;
using Clinora.Business.Security;
using Clinora.Business.Services;
using Clinora.UI.Common;

namespace Clinora.UI.Modules.Ai;

/// <summary>History of AI analyses of a patient, with the fallback trail and doctor review.</summary>
public partial class AiReportListControl : BaseModuleControl
{
    private readonly IAiReportService _reports;
    private readonly IPatientService _patients;

    public AiReportListControl(
        IAiReportService reports,
        IPatientService patients,
        IUserSessionContext session,
        ExceptionPresenter presenter)
    {
        _reports = reports;
        _patients = patients;
        InitializeComponent();
        Attach(presenter);
        GridHelpers.TranslateCells(viewControl);

        btnReview.Enabled = session.Has(Permission.UseAi);
        btnReview.Click += OnReview;
        searchPatient.EditValueChanged += (_, _) =>
        {
            // Rows of the previously chosen patient are cleared at once.
            gridControl.DataSource = null;
            memoDetail.Text = string.Empty;
            Reload();
        };
        viewControl.FocusedRowObjectChanged += (_, _) => ShowDetail();
    }

    protected override async Task LoadDataAsync(CancellationToken cancellationToken)
    {
        if (searchPatient.Properties.DataSource is null)
        {
            await LoadPatientsAsync(cancellationToken);
        }

        await LoadReportsAsync(cancellationToken);
    }

    private async Task LoadPatientsAsync(CancellationToken cancellationToken)
    {
        var patients = await _patients.SearchAsync(null, take: 500, cancellationToken: cancellationToken);
        searchPatient.Properties.DataSource = patients.ToList();
        searchPatient.Properties.ValueMember = nameof(PatientListItem.Id);
        searchPatient.Properties.DisplayMember = nameof(PatientListItem.FullName);
        searchPatientView.Columns.Clear();
        searchPatientView.Columns.AddVisible(nameof(PatientListItem.FullName), "Ad Soyad");
        searchPatientView.Columns.AddVisible(nameof(PatientListItem.ProtocolNumber), "Protokol");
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
                await LoadReportsAsync(cancellationToken);
            });
        }
    }

    private void ShowDetail()
        => memoDetail.Text = viewControl.Focused<AiReportDto>() is { } report ? Describe(report) : string.Empty;

    private static string Describe(AiReportDto report)
    {
        var text = new StringBuilder();
        if (report.Anamnesis is { } anamnesis)
        {
            text.AppendLine($"Şikâyet: {anamnesis.ChiefComplaint}")
                .AppendLine($"Bulgular: {string.Join("; ", anamnesis.ObjectiveFindings)}")
                .AppendLine($"Ön değerlendirme: {anamnesis.PreliminaryAssessment}")
                .AppendLine($"Tetkikler: {string.Join(", ", anamnesis.RecommendedTests.Select(t => t.Name))}");
        }

        if (report.Risk is { } risk)
        {
            text.AppendLine(risk.Summary);
            foreach (var finding in risk.Findings)
            {
                text.AppendLine($"[{Captions.Of(finding.Severity)}] ({Captions.Of(finding.Source)}) {finding.Subject} / {finding.ConflictsWith}: {finding.Explanation}");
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
        }

        if (report.Summary is { } summary)
        {
            text.AppendLine(summary.Overview);
            foreach (var highlight in summary.Highlights)
            {
                text.AppendLine($"- {highlight}");
            }

            text.AppendLine($"Bakılacaklar: {string.Join("; ", summary.FollowUps)}");
        }

        return text.ToString();
    }
}
