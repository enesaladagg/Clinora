using Clinora.Business.Services;
using Clinora.Entities.Common;
using Clinora.UI.Common;
using DevExpress.Utils;
using DevExpress.XtraCharts;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGauges.Win;
using DevExpress.XtraGauges.Win.Gauges.Circular;

namespace Clinora.UI.Modules.Dashboard;

/// <summary>Executive overview: key figures, rate gauges and appointment distribution.</summary>
public partial class DashboardModule : BaseModuleControl
{
    private readonly IDashboardService _dashboard;
    private readonly ArcScaleComponent _occupancy;
    private readonly ArcScaleComponent _completion;
    private readonly ArcScaleComponent _attendance;

    public DashboardModule(IDashboardService dashboard, ExceptionPresenter presenter)
    {
        _dashboard = dashboard;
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

        var today = DateTime.Today;
        dateFrom.EditValue = today.AddDays(-30);
        dateTo.EditValue = today.AddDays(7);
        btnRefresh.Click += (_, _) => Reload();
    }

    protected override async Task LoadDataAsync(CancellationToken cancellationToken)
    {
        var from = dateFrom.EditValue is DateTime start ? DateOnly.FromDateTime(start) : DateOnly.FromDateTime(DateTime.Today);
        var to = dateTo.EditValue is DateTime end ? DateOnly.FromDateTime(end) : from;
        var snapshot = await _dashboard.GetAsync(from, to, cancellationToken);
        Show(snapshot);
    }

    private void Show(DashboardSnapshot snapshot)
    {
        Fill(kpiPatients, snapshot.TotalPatients.ToString(TurkishText.Culture), "Kayıtlı hasta");
        Fill(kpiToday, snapshot.TodayAppointments.ToString(TurkishText.Culture), "Bugünkü randevu");
        Fill(kpiPeriod, snapshot.PeriodAppointments.ToString(TurkishText.Culture), "Dönem randevusu");
        Fill(kpiPlans, snapshot.ActiveTherapyPlans.ToString(TurkishText.Culture), "Süren tedavi planı");
        Fill(kpiNoShow, $"%{snapshot.NoShowPercent}", "Gelmeme oranı");

        _occupancy.Value = snapshot.OccupancyPercent;
        _completion.Value = snapshot.PlanCompletionPercent;
        _attendance.Value = snapshot.SessionAttendancePercent;
        itemGaugeOccupancy.Text = $"Klinik doluluk: %{snapshot.OccupancyPercent}";
        itemGaugeCompletion.Text = $"Tedavi planı tamamlanma: %{snapshot.PlanCompletionPercent}";
        itemGaugeAttendance.Text = $"Seansa katılım: %{snapshot.SessionAttendancePercent}";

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

    private static ArcScaleComponent Gauge(GaugeControl control)
    {
        var gauge = (CircularGauge)control.AddCircularGauge();
        gauge.AddDefaultElements();
        var scale = gauge.Scales[0];
        scale.MinValue = 0;
        scale.MaxValue = 100;
        scale.MajorTickCount = 6;
        scale.MajorTickmark.FormatString = "{0:F0}";
        return scale;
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
