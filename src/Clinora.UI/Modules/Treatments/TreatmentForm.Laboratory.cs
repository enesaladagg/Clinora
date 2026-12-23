using Clinora.Business.Dtos;
using Clinora.Business.Services;
using Clinora.Entities.Common;
using Clinora.UI.Common;
using DevExpress.Utils;
using DevExpress.XtraCharts;

namespace Clinora.UI.Modules.Treatments;

/// <summary>The laboratory tab: all values of the patient and how the chosen test changed over time.</summary>
public partial class TreatmentForm
{
    private readonly ILabService _laboratory;
    private List<LabRow> _labRows = [];
    private bool _canOrderTests;

    private void InitializeLaboratory()
    {
        GridHelpers.TranslateCells(viewLaboratory);
        LabGrid.Emphasize(viewLaboratory, colLaboratoryValue);
        btnLabOrder.Click += (_, _) => OpenChild(() => _dialogs.Create<LabOrderForm>(new TreatmentTarget(_treatmentId)));
        btnLabResult.Click += (_, _) => EnterLabResults();
        btnLabCancel.Click += (_, _) => CancelLabOrder();
        btnLabPdf.Click += (_, _) => SaveLabPdf();
        viewLaboratory.DoubleClick += (_, _) =>
        {
            if (btnLabResult.Enabled)
            {
                EnterLabResults();
            }
        };
        viewLaboratory.FocusedRowObjectChanged += (_, _) => ShowChosenTest();
    }

    /// <summary>Keeps the chosen line across a refresh; at first the newest one is chosen.</summary>
    private void ShowLaboratory(IReadOnlyList<LabResultDto> lines)
    {
        var chosen = viewLaboratory.Focused<LabRow>()?.Id;
        _labRows = lines.Select(l => new LabRow(l)).ToList();
        gridLaboratory.DataSource = _labRows;
        var row = Math.Max(0, _labRows.FindIndex(r => r.Id == chosen));
        viewLaboratory.FocusedRowHandle = viewLaboratory.GetRowHandle(row);
        ShowChosenTest();
    }

    private void ShowChosenTest()
    {
        var chosen = viewLaboratory.Focused<LabRow>();
        btnLabOrder.Enabled = _canOrderTests;
        btnLabResult.Enabled = chosen is { CanEnter: true };
        btnLabCancel.Enabled = chosen is { CanCancel: true };
        btnLabPdf.Enabled = chosen is not null && _labRows.Any(r => r.OrderId == chosen.OrderId && r.Value is not null);
        ShowTrend(chosen);
    }

    private void EnterLabResults()
    {
        if (viewLaboratory.Focused<LabRow>() is { } row)
        {
            OpenChild(() => _dialogs.Create<LabResultForm>(new LabOrderTarget(row.OrderId)));
        }
    }

    /// <summary>One report per order: every test asked for together with the chosen one.</summary>
    private void SaveLabPdf()
    {
        if (_detail is null || viewLaboratory.Focused<LabRow>() is not { } row)
        {
            return;
        }

        SaveDocument(
            ClinicalDocuments.LaboratoryName(_detail.Document.ProtocolNumber, row.OrderedAt),
            async path => await ClinicalDocuments.WriteLaboratoryAsync(await _laboratory.GetReportAsync(row.OrderId), path));
    }

    private void CancelLabOrder()
    {
        if (viewLaboratory.Focused<LabRow>() is not { } row)
        {
            return;
        }

        var tests = string.Join(", ", _labRows.Where(r => r.OrderId == row.OrderId).Select(r => r.TestName));
        if (GridHelpers.Confirm(this, $"Bu tetkik istemi iptal edilsin mi?\n{tests}"))
        {
            Act(token => _laboratory.CancelOrderAsync(row.OrderId, token), "Tetkik istemi iptal edildi");
        }
    }

    private void ShowTrend(LabRow? chosen)
    {
        chartLaboratory.Series.Clear();
        chartLaboratory.Titles.Clear();
        chartLaboratory.Legend.Visibility = DefaultBoolean.False;
        chartLaboratory.BorderOptions.Visibility = DefaultBoolean.False;
        chartLaboratory.EmptyChartText.Text = chosen is null
            ? "Tetkik istendiğinde değişim grafiği burada görünür"
            : $"{chosen.TestName} için henüz sonuç girilmedi";
        chartLaboratory.EmptyChartText.TextColor = ClinoraTheme.Muted;
        chartLaboratory.EmptyChartText.Font = ClinoraTheme.Body;
        var values = _labRows
            .Where(r => r.TestCode == chosen?.TestCode && r.Value is not null)
            .OrderBy(r => r.OrderedAt)
            .ToList();
        if (chosen is null || values.Count == 0)
        {
            return;
        }

        chartLaboratory.Titles.Add(new ChartTitle
        {
            Text = $"{chosen.TestName} ({chosen.Unit}), referans: {chosen.Range}",
            Font = ClinoraTheme.MetaStrong,
            TextColor = ClinoraTheme.Ink,
            Alignment = StringAlignment.Near,
            EnableAntialiasing = DefaultBoolean.True,
        });

        var series = new Series(chosen.TestName, ViewType.Line) { ArgumentScaleType = ScaleType.Qualitative };
        foreach (var row in values)
        {
            // Equal steps per visit: two reports a year apart would otherwise push the rest together.
            var point = new SeriesPoint($"{ClinicTime.ToLocal(row.OrderedAt):dd.MM.yyyy HH:mm}", (double)row.Value!.Value);
            if (row.IsAbnormal)
            {
                point.Color = ClinoraTheme.Coral;
            }

            series.Points.Add(point);
        }

        series.View.Color = ClinoraTheme.Primary;
        ((LineSeriesView)series.View).MarkerVisibility = DefaultBoolean.True;
        series.LabelsVisibility = DefaultBoolean.True;
        series.Label.TextPattern = "{V:0.##}";
        series.Label.Font = ClinoraTheme.MetaStrong;
        series.Label.TextColor = ClinoraTheme.Ink;
        series.Label.EnableAntialiasing = DefaultBoolean.True;
        series.Label.BackColor = Color.Transparent;
        series.Label.Border.Visibility = DefaultBoolean.False;
        series.Label.LineVisibility = DefaultBoolean.False;
        chartLaboratory.Series.Add(series);

        if (chartLaboratory.Diagram is XYDiagram diagram)
        {
            StyleTrend(diagram, chosen, values);
        }
    }

    /// <summary>The normal area is tinted, and the axis always shows it, so a value can be judged by its place.</summary>
    private static void StyleTrend(XYDiagram diagram, LabRow test, List<LabRow> values)
    {
        List<double> marks = [.. values.Select(v => (double)v.Value!.Value)];
        marks.AddRange(new[] { test.Low, test.High }.Where(l => l is not null).Select(l => (double)l!.Value));
        var margin = Math.Max((marks.Max() - marks.Min()) * 0.2, marks.Max() * 0.05);
        var bottom = test.Low is null ? 0 : Math.Max(0, marks.Min() - margin);
        var top = Math.Max(marks.Max() + margin, bottom + 1);

        var axis = diagram.AxisY;
        axis.WholeRange.SetMinMaxValues(bottom, top);
        axis.VisualRange.SetMinMaxValues(bottom, top);
        axis.WholeRange.SideMarginsValue = axis.VisualRange.SideMarginsValue = 0;
        axis.GridLines.Color = ClinoraTheme.Gridline;
        axis.Strips.Clear();
        axis.Strips.Add(new Strip("Referans", (double?)test.Low ?? bottom, (double?)test.High ?? top)
        {
            Color = Color.FromArgb(120, Tone.Success.Back),
            ShowInLegend = false,
        });
        diagram.AxisX.Label.Font = axis.Label.Font = ClinoraTheme.Meta;
        diagram.AxisX.Label.TextColor = axis.Label.TextColor = ClinoraTheme.Muted;
        diagram.DefaultPane.BorderVisible = false;
        // The chart hides its axes by itself when it is small; the dates and scores must stay readable.
        diagram.AxisX.Visibility = diagram.AxisY.Visibility = DefaultBoolean.True;
    }
}
