using Clinora.Business.Security;
using Clinora.Business.Services;
using Clinora.Entities.Common;
using Clinora.UI.Common;
using Clinora.UI.Modules.Ai;
using Clinora.UI.Shell;
using DevExpress.Utils;
using DevExpress.XtraGauges.Core.Base;
using DevExpress.XtraGauges.Core.Drawing;
using DevExpress.XtraGauges.Core.Model;
using DevExpress.XtraCharts;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGauges.Win;
using DevExpress.XtraGauges.Win.Gauges.Circular;
using DevExpress.XtraLayout;

namespace Clinora.UI.Modules.Dashboard;

/// <summary>Executive overview: key figures, rate gauges and appointment distribution.</summary>
public partial class DashboardModule : BaseModuleControl
{
    private readonly IDashboardService _dashboard;
    private readonly IAiReportService _aiReports;
    private readonly bool _reviewsAi;
    private Guid? _pendingPatient;
    private readonly Meter _occupancy;
    private readonly Meter _completion;
    private readonly Meter _attendance;

    public DashboardModule(
        IDashboardService dashboard,
        IAiReportService aiReports,
        IUserSessionContext session,
        ExceptionPresenter presenter)
    {
        _dashboard = dashboard;
        _aiReports = aiReports;
        _reviewsAi = session.Has(Permission.UseAi);
        InitializeComponent();
        Attach(presenter);

        StyleCard(kpiPatients, Color.FromArgb(46, 134, 222));
        StyleCard(kpiToday, Color.FromArgb(39, 174, 96));
        StyleCard(kpiPeriod, Color.FromArgb(142, 68, 173));
        StyleCard(kpiPlans, Color.FromArgb(211, 84, 0));
        StyleCard(kpiNoShow, Color.FromArgb(192, 57, 43));

        _occupancy = Gauge(gaugeOccupancy);
        _completion = Gauge(gaugeCompletion);
        _attendance = Gauge(gaugeAttendance);
        foreach (var item in new[] { itemGaugeOccupancy, itemGaugeCompletion, itemGaugeAttendance })
        {
            item.TextLocation = Locations.Top;
        }

        itemGaugeOccupancy.Text = "Klinik doluluk";
        itemGaugeCompletion.Text = "Tedavi planı tamamlanma";
        itemGaugeAttendance.Text = "Seansa katılım";

        // Without a fixed height the layout cuts the second line of the cards off.
        var cardHeight = LogicalToDeviceUnits(86);
        foreach (var item in new[] { itemKpiPatients, itemKpiToday, itemKpiPeriod, itemKpiPlans, itemKpiNoShow })
        {
            item.SizeConstraintsType = SizeConstraintsType.Custom;
            item.MaxSize = new Size(0, cardHeight);
            item.MinSize = new Size(1, cardHeight);
        }

        var today = DateTime.Today;
        dateFrom.EditValue = today.AddDays(-30);
        dateTo.EditValue = today.AddDays(7);
        btnRefresh.Click += (_, _) => Reload();
        btnAiPending.Click += (_, _) => OpenPendingReports();
        // Only someone who can approve analyses is reminded of them.
        itemBtnAiPending.Visibility = _reviewsAi
            ? DevExpress.XtraLayout.Utils.LayoutVisibility.Always
            : DevExpress.XtraLayout.Utils.LayoutVisibility.Never;
    }

    protected override async Task LoadDataAsync(CancellationToken cancellationToken)
    {
        var from = dateFrom.EditValue is DateTime start ? DateOnly.FromDateTime(start) : DateOnly.FromDateTime(DateTime.Today);
        var to = dateTo.EditValue is DateTime end ? DateOnly.FromDateTime(end) : from;
        var snapshot = await _dashboard.GetAsync(from, to, cancellationToken);
        Show(snapshot);
        if (_reviewsAi)
        {
            ShowPending(await _aiReports.GetPendingAsync(cancellationToken));
        }
    }

    private void ShowPending(AiPendingSummary pending)
    {
        _pendingPatient = pending.PatientId;
        btnAiPending.Enabled = pending.Count > 0;
        btnAiPending.Text = pending.Count == 0
            ? "Onay bekleyen AI raporu yok"
            : $"Onayınızı bekleyen {pending.Count} AI raporu"
                + (pending.HighRiskCount > 0 ? $" · {pending.HighRiskCount} yüksek riskli" : string.Empty);
        btnAiPending.Appearance.ForeColor = pending.HighRiskCount > 0 ? Color.FromArgb(192, 57, 43) : Color.Empty;
        btnAiPending.Appearance.Options.UseForeColor = pending.HighRiskCount > 0;
    }

    private void OpenPendingReports()
    {
        if (_pendingPatient is { } patient && FindForm() is MainForm main
            && main.OpenModule("aireports") is AiReportListControl reports)
        {
            reports.ShowPatient(patient);
        }
    }

    private void Show(DashboardSnapshot snapshot)
    {
        Fill(kpiPatients, snapshot.TotalPatients.ToString(TurkishText.Culture), "Kayıtlı hasta");
        Fill(kpiToday, snapshot.TodayAppointments.ToString(TurkishText.Culture), "Bugünkü randevu");
        Fill(kpiPeriod, snapshot.PeriodAppointments.ToString(TurkishText.Culture), "Dönem randevusu");
        Fill(kpiPlans, snapshot.ActiveTherapyPlans.ToString(TurkishText.Culture), "Süren tedavi planı");
        Fill(kpiNoShow, $"%{snapshot.NoShowPercent}", "Gelmeme oranı");

        _occupancy.Show(snapshot.OccupancyPercent);
        _completion.Show(snapshot.PlanCompletionPercent);
        _attendance.Show(snapshot.SessionAttendancePercent);

        Plot(chartDaily, "Günlük randevu sayısı", ViewType.Bar,
            snapshot.ByDay.Select(d => (d.Date.ToString("dd.MM", TurkishText.Culture), d.Count)));
        Plot(chartDepartments, "Bölümlere göre randevu", ViewType.Doughnut,
            snapshot.ByDepartment.Select(d => (d.Name, d.Count)));
        Plot(chartPlans, "Tedavi planı durumları", ViewType.Bar,
            snapshot.TherapyPlanStatuses.Select(s => (Captions.Of(s.Status), s.Count)));
    }

    private static void StyleCard(LabelControl card, Color color)
    {
        card.AllowHtmlString = true;
        card.AutoSizeMode = LabelAutoSizeMode.None;
        card.BorderStyle = BorderStyles.NoBorder;
        card.Appearance.BackColor = color;
        card.Appearance.ForeColor = Color.White;
        card.Appearance.Options.UseBackColor = true;
        card.Appearance.Options.UseForeColor = true;
        card.Appearance.TextOptions.HAlignment = HorzAlignment.Center;
        card.Appearance.TextOptions.VAlignment = VertAlignment.Center;
        card.Appearance.Options.UseTextOptions = true;
    }

    private static void Fill(LabelControl card, string value, string caption)
        => card.Text = $"<size=20><b>{value}</b></size><br>{caption}";

    /// <summary>A ring that fills with the rate and carries the number in its middle.</summary>
    private static Meter Gauge(GaugeControl control)
    {
        var gauge = (CircularGauge)control.AddCircularGauge();
        var center = new PointF2D(125F, 125F);

        var scale = gauge.AddScale();
        scale.Center = center;
        scale.RadiusX = scale.RadiusY = 100F;
        scale.StartAngle = -225F;
        scale.EndAngle = 45F;
        scale.MinValue = 0;
        scale.MaxValue = 100;
        scale.MajorTickCount = 2;
        scale.MinorTickCount = 0;
        scale.MajorTickmark.ShowText = false;
        scale.MajorTickmark.ShowTick = false;

        var ring = gauge.AddRangeBar();
        ring.ArcScale = scale;
        // The ring runs from this radius out to the scale radius minus EndOffset.
        ring.StartOffset = 72F;
        ring.EndOffset = 0F;
        ring.RoundedCaps = true;
        ring.ShowBackground = true;
        ring.AppearanceRangeBar.BackgroundBrush = new SolidBrushObject(Color.FromArgb(222, 228, 235));
        ring.AppearanceRangeBar.ContentBrush = new SolidBrushObject(Color.FromArgb(11, 95, 179));

        var label = gauge.AddLabel();
        label.Position = center;
        label.Size = new SizeF(150F, 70F);
        label.AppearanceText.Font = new Font("Segoe UI", 28F, FontStyle.Bold);
        label.AppearanceText.TextBrush = new SolidBrushObject(Color.FromArgb(33, 33, 33));
        label.ZOrder = -100;

        return new Meter(scale, label);
    }

    private sealed record Meter(ArcScaleComponent Scale, DevExpress.XtraGauges.Win.Base.LabelComponent Label)
    {
        public void Show(int percent)
        {
            Scale.Value = percent;
            Label.Text = $"%{percent}";
        }
    }

    private static void Plot(ChartControl chart, string title, ViewType type, IEnumerable<(string Argument, int Value)> points)
    {
        // Keep titles and axis labels; adaptive layout would hide them in a compact dashboard.
        chart.AutoLayout = false;
        chart.Series.Clear();
        chart.Titles.Clear();
        chart.Titles.Add(new ChartTitle { Text = title, Font = new Font("Segoe UI", 10F) });

        // Arguments are captions: "07.11" must not be read as a date.
        var series = new Series(title, type) { ArgumentScaleType = ScaleType.Qualitative };
        foreach (var (argument, value) in points)
        {
            series.Points.Add(new SeriesPoint(argument, value));
        }

        var circular = type == ViewType.Doughnut;
        series.LabelsVisibility = DefaultBoolean.True;
        if (circular)
        {
            series.Label.TextPattern = "{V}";
            series.LegendTextPattern = "{A}";
        }

        chart.Series.Add(series);
        chart.Legend.Visibility = circular ? DefaultBoolean.True : DefaultBoolean.False;
    }
}
