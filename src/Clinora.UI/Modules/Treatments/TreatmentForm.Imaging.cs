using Clinora.Business.Dtos;
using Clinora.Business.Services;
using Clinora.UI.Common;

namespace Clinora.UI.Modules.Treatments;

/// <summary>The imaging tab: examinations of the patient, their reports and pictures.</summary>
public partial class TreatmentForm
{
    private readonly IImagingService _imaging;

    private void InitializeImaging()
    {
        GridHelpers.TranslateCells(viewImaging);
        // What was found is written under each line, so the reports need not be opened one by one.
        viewImaging.PreviewFieldName = nameof(ImagingRow.Conclusion);
        viewImaging.OptionsView.ShowPreview = true;
        viewImaging.OptionsView.AutoCalcPreviewLineCount = true;
        btnImagingOrder.Click += (_, _) => OpenChild(() => _dialogs.Create<ImagingOrderForm>(new TreatmentTarget(_treatmentId)));
        btnImagingReport.Click += (_, _) => OpenImagingReport();
        btnImagingCancel.Click += (_, _) => CancelImaging();
        btnImagingPdf.Click += (_, _) => SaveImagingPdf();
        viewImaging.DoubleClick += (_, _) =>
        {
            if (btnImagingReport.Enabled)
            {
                OpenImagingReport();
            }
        };
        viewImaging.FocusedRowObjectChanged += (_, _) => UpdateImagingButtons();
    }

    /// <summary>Keeps the chosen line across a refresh; at first the newest one is chosen.</summary>
    private void ShowImaging(IReadOnlyList<ImagingOrderDto> orders)
    {
        var chosen = viewImaging.Focused<ImagingRow>()?.Id;
        var rows = orders.Select(o => new ImagingRow(o)).ToList();
        gridImaging.DataSource = rows;
        viewImaging.FocusedRowHandle = viewImaging.GetRowHandle(Math.Max(0, rows.FindIndex(r => r.Id == chosen)));
        UpdateImagingButtons();
    }

    private void UpdateImagingButtons()
    {
        var chosen = viewImaging.Focused<ImagingRow>();
        btnImagingOrder.Enabled = _canOrderTests;
        btnImagingReport.Enabled = chosen is { CanOpen: true };
        btnImagingCancel.Enabled = chosen is { CanCancel: true };
        btnImagingPdf.Enabled = chosen is { IsReported: true };
    }

    private void OpenImagingReport()
    {
        if (viewImaging.Focused<ImagingRow>() is { } row)
        {
            OpenChild(() => _dialogs.Create<ImagingReportForm>(new ImagingTarget(row.Id)));
        }
    }

    private void CancelImaging()
    {
        if (viewImaging.Focused<ImagingRow>() is { } row
            && GridHelpers.Confirm(this, $"Bu görüntüleme istemi iptal edilsin mi?\n{row.Examination}"))
        {
            Act(token => _imaging.CancelAsync(row.Id, token), "Görüntüleme istemi iptal edildi");
        }
    }

    private void SaveImagingPdf()
    {
        if (_detail is not null && viewImaging.Focused<ImagingRow>() is { } row)
        {
            SaveDocument(
                ClinicalDocuments.ImagingName(row.ProtocolNumber, row.OrderedAt),
                async path => await ClinicalDocuments.WriteImagingAsync(await _imaging.GetAsync(row.Id), path));
        }
    }
}
