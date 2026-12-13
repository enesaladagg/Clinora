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

        // Calm white cards on a light canvas; colour is kept for the icon and for warnings.
        layoutMain.BackColor = Canvas;
        // Each figure has its own hue, so the row reads as five things rather than one colour.
        StyleCard(kpiPatients, "patients", Theme.Hex(Theme.Primary));
        StyleCard(kpiToday, "calendar", Theme.Hex(Theme.Teal));
        StyleCard(kpiPeriod, "dashboard", Theme.Hex(Theme.Violet));
        StyleCard(kpiPlans, "clipboard", Theme.Hex(Theme.Amber));
        StyleCard(kpiNoShow, "ban", Theme.Hex(Theme.Rose));

        _occupancy = Gauge(gaugeOccupancy, Theme.Primary);
        _completion = Gauge(gaugeCompletion, Theme.Green);
        _attendance = Gauge(gaugeAttendance, Theme.Teal);
        foreach (var item in new[] { itemGaugeOccupancy, itemGaugeCompletion, itemGaugeAttendance })
        {
            item.TextLocation = Locations.Top;
            item.AppearanceItemCaption.TextOptions.HAlignment = HorzAlignment.Center;
            item.AppearanceItemCaption.Options.UseTextOptions = true;
            item.AppearanceItemCaption.Font = new Font("Segoe UI", 10.5F);
            item.AppearanceItemCaption.ForeColor = TextColor;
            item.AppearanceItemCaption.Options.UseFont = true;
            item.AppearanceItemCaption.Options.UseForeColor = true;
        }

        itemGaugeOccupancy.Text = "Klinik doluluk";
        itemGaugeCompletion.Text = "Plan tamamlanma";
        itemGaugeAttendance.Text = "Seansa katılım";
        grpRates.AppearanceGroup.Font = new Font("Segoe UI Semibold", 11F);
        grpRates.AppearanceGroup.Options.UseFont = true;
        grpRates.AppearanceGroup.BackColor = Color.White;
        grpRates.AppearanceGroup.Options.UseBackColor = true;

        // Without a fixed height the layout cuts the second line of the cards off.
        var cardHeight = LogicalToDeviceUnits(88);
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
        btnWeek.Click += (_, _) => ShowRange(StartOfWeek(DateTime.Today), DateTime.Today.AddDays(6 - DaysSinceMonday(DateTime.Today)));
        btnMonth.Click += (_, _) => ShowRange(new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1),
            new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddMonths(1).AddDays(-1));
        btn30Days.Click += (_, _) => ShowRange(DateTime.Today.AddDays(-29), DateTime.Today);
        foreach (var preset in new[] { btnWeek, btnMonth, btn30Days })
        {
            preset.ButtonStyle = BorderStyles.UltraFlat;
        }
        btnAiPending.Click += (_, _) => OpenPendingReports();
        // Only someone who can approve analyses is reminded of them.
        itemBtnAiPending.Visibility = _reviewsAi
            ? DevExpress.XtraLayout.Utils.LayoutVisibility.Always
            : DevExpress.XtraLayout.Utils.LayoutVisibility.Never;
    }

    private static readonly Color Canvas = Color.FromArgb(245, 247, 250);
    private static readonly Color TextColor = Color.FromArgb(31, 41, 55);
    private static readonly Color MutedText = Color.FromArgb(107, 114, 128);
    private static readonly Color Gridline = Color.FromArgb(238, 241, 245);

    private static int DaysSinceMonday(DateTime day) => ((int)day.DayOfWeek + 6) % 7;

    private static DateTime StartOfWeek(DateTime day) => day.AddDays(-DaysSinceMonday(day));

    private void ShowRange(DateTime from, DateTime to)
    {
        dateFrom.EditValue = from;
        dateTo.EditValue = to;
        Reload();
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
            : $"{pending.Count} AI raporu onay bekliyor"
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
        // A doctor's panel speaks about their own work, so the captions say so.
        var mine = snapshot.IsPersonal;
        Fill(kpiPatients, snapshot.TotalPatients.ToString(TurkishText.Culture), mine ? "Hastalarım" : "Kayıtlı hasta");
        Fill(kpiToday, snapshot.TodayAppointments.ToString(TurkishText.Culture), mine ? "Bugünkü randevularım" : "Bugünkü randevu");
        Fill(kpiPeriod, snapshot.PeriodAppointments.ToString(TurkishText.Culture), mine ? "Dönem randevularım" : "Dönem randevusu");
        Fill(kpiPlans, snapshot.ActiveTherapyPlans.ToString(TurkishText.Culture), mine ? "Süren planlarım" : "Süren tedavi planı");
        itemGaugeOccupancy.Text = mine ? "Takvim doluluğum" : "Klinik doluluk";
        grpRates.Text = mine ? "Dönem oranlarım" : "Dönem oranları";
        Fill(kpiNoShow, $"%{snapshot.NoShowPercent}", "Gelmeme oranı", snapshot.NoShowPercent > 10 ? "#C62828" : null);

        _occupancy.Show(snapshot.HasWorkingHours ? snapshot.OccupancyPercent : null);
        _completion.Show(snapshot.HasClosedPlans ? snapshot.PlanCompletionPercent : null);
        _attendance.Show(snapshot.HasSessions ? snapshot.SessionAttendancePercent : null);

        Plot(chartDaily, mine ? "Günlük randevularım" : "Günlük randevu sayısı", ViewType.Bar,
            snapshot.ByDay.Select(d => (d.Date.ToString("dd.MM", TurkishText.Culture), d.Count, Theme.Primary)));
        if (mine)
        {
            Plot(chartDepartments, "Randevu türlerim", ViewType.Doughnut,
                (snapshot.ByType ?? []).Select((t, i) => (Captions.Of(t.Type), t.Count, Theme.Categorical[i % Theme.Categorical.Length])));
        }
        else
        {
            Plot(chartDepartments, "Bölümlere göre randevu", ViewType.Doughnut,
                snapshot.ByDepartment.Select((d, i) => (d.Name, d.Count, Theme.Categorical[i % Theme.Categorical.Length])));
        }

        Plot(chartPlans, mine ? "Tedavi planlarımın durumu" : "Tedavi planı durumları", ViewType.Bar,
            snapshot.TherapyPlanStatuses.Select(s => (Captions.Of(s.Status), s.Count, StatusColors.Strong(s.Status))));
    }

    private void StyleCard(LabelControl card, string icon, string iconColor)
    {
        card.AllowHtmlString = true;
        card.AutoSizeMode = LabelAutoSizeMode.None;
        card.BorderStyle = BorderStyles.Simple;
        card.Appearance.BackColor = Color.White;
        card.Appearance.ForeColor = TextColor;
        card.Appearance.BorderColor = Color.FromArgb(227, 232, 239);
        card.Appearance.Options.UseBackColor = true;
        card.Appearance.Options.UseForeColor = true;
        card.Appearance.Options.UseBorderColor = true;
        card.Appearance.TextOptions.HAlignment = HorzAlignment.Near;
        card.Appearance.TextOptions.VAlignment = VertAlignment.Center;
        card.Appearance.Options.UseTextOptions = true;
        card.Padding = new Padding(LogicalToDeviceUnits(18), 0, LogicalToDeviceUnits(8), 0);
        card.ImageOptions.SvgImage = Icons.Get(icon, iconColor);
        card.ImageOptions.SvgImageSize = new Size(LogicalToDeviceUnits(30), LogicalToDeviceUnits(30));
        card.ImageAlignToText = ImageAlignToText.LeftCenter;
        card.IndentBetweenImageAndText = LogicalToDeviceUnits(16);
    }

    private static void Fill(LabelControl card, string value, string caption, string? valueColor = null)
    {
        var number = valueColor is null ? $"<b>{value}</b>" : $"<b><color={valueColor}>{value}</color></b>";
        card.Text = $"<size=20>{number}</size><br><color=107,114,128>{caption}</color>";
    }

    /// <summary>A ring that fills with the rate and carries the number in its middle.</summary>
    private static Meter Gauge(GaugeControl control, Color color)
    {
        control.BorderStyle = BorderStyles.NoBorder;
        control.BackColor = Color.White;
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
        ring.StartOffset = 80F;
        ring.EndOffset = 0F;
        ring.RoundedCaps = true;
        ring.ShowBackground = true;
        ring.AppearanceRangeBar.BackgroundBrush = new SolidBrushObject(Color.FromArgb(222, 228, 235));
        ring.AppearanceRangeBar.ContentBrush = new SolidBrushObject(color);

        var label = gauge.AddLabel();
        label.Position = center;
        label.Size = new SizeF(150F, 70F);
        label.AppearanceText.Font = new Font("Segoe UI Semibold", 30F);
        label.AppearanceText.TextBrush = new SolidBrushObject(Color.FromArgb(33, 33, 33));
        label.ZOrder = -100;

        return new Meter(scale, label);
    }

    private sealed record Meter(ArcScaleComponent Scale, DevExpress.XtraGauges.Win.Base.LabelComponent Label)
    {
        /// <summary>Null means there was nothing to measure in the range.</summary>
        public void Show(int? percent)
        {
            Scale.Value = percent ?? 0;
            Label.Text = percent is { } value ? $"%{value}" : "—";
        }
    }

    // Chart text uses the same face as the rest of the application, smoothed and a little larger than the default.
    private static readonly Font ChartText = new("Segoe UI", 10F);
    private static readonly Font AxisText = new("Segoe UI", 9F);
    private static readonly Font ValueText = new("Segoe UI Semibold", 9.5F);

    private static void Plot(ChartControl chart, string title, ViewType type, IEnumerable<(string Argument, int Value, Color Color)> points)
    {
        // Keep titles and axis labels; adaptive layout would hide them in a compact dashboard.
        chart.AutoLayout = false;
        chart.BackColor = Color.White;
        chart.BorderOptions.Visibility = DefaultBoolean.False;
        chart.Padding.All = 8;
        chart.CrosshairEnabled = DefaultBoolean.False;
        chart.ToolTipEnabled = DefaultBoolean.True;
        chart.Series.Clear();
        chart.Titles.Clear();
        chart.EmptyChartText.Text = "Bu aralıkta gösterilecek veri yok";
        chart.EmptyChartText.TextColor = MutedText;
        chart.Titles.Add(new ChartTitle
        {
            Text = title,
            Font = new Font("Segoe UI Semibold", 11F),
            TextColor = TextColor,
            Alignment = StringAlignment.Near,
            Indent = 8,
            EnableAntialiasing = DefaultBoolean.True,
        });

        // Arguments are captions: "07.11" must not be read as a date.
        var series = new Series(title, type) { ArgumentScaleType = ScaleType.Qualitative };
        foreach (var (argument, value, color) in points)
        {
            series.Points.Add(new SeriesPoint(argument, value) { Color = color });
        }

        var circular = type == ViewType.Doughnut;
        series.ToolTipPointPattern = circular ? "{A}: {V} ({VP:0%})" : "{A}: {V}";
        if (circular)
        {
            // Shares read better than raw counts; the legend sits beside the ring.
            series.LabelsVisibility = DefaultBoolean.True;
            series.Label.TextPattern = "{VP:0%}";
            series.LegendTextPattern = "{A}   {V}";
            ((PieSeriesLabel)series.Label).Position = PieSeriesLabelPosition.Inside;
            series.Label.TextColor = Color.White;
            series.Label.Font = ValueText;
            series.Label.EnableAntialiasing = DefaultBoolean.True;
            series.Label.Border.Visibility = DefaultBoolean.False;
            series.Label.BackColor = Color.Transparent;
            ((DoughnutSeriesView)series.View).HoleRadiusPercent = 58;
            chart.Legend.AlignmentHorizontal = LegendAlignmentHorizontal.RightOutside;
            chart.Legend.AlignmentVertical = LegendAlignmentVertical.Center;
            chart.Legend.Border.Visibility = DefaultBoolean.False;
            chart.Legend.BackColor = Color.Transparent;
            chart.Legend.TextColor = TextColor;
            chart.Legend.Font = ChartText;
            chart.Legend.EnableAntialiasing = DefaultBoolean.True;
            chart.Legend.VerticalIndent = 8;
            chart.Legend.TextOffset = 8;
            chart.Legend.MarkerSize = new Size(12, 12);
            // Plain colour squares instead of the default little ring segments.
            chart.CustomDrawSeriesPoint -= DrawSquareMarker;
            chart.CustomDrawSeriesPoint += DrawSquareMarker;
        }
        else
        {
            // Values stay on the bars only when there are few of them; a busy daily chart uses tooltips.
            series.LabelsVisibility = series.Points.Count <= 8 ? DefaultBoolean.True : DefaultBoolean.False;
            series.Label.Border.Visibility = DefaultBoolean.False;
            series.Label.BackColor = Color.Transparent;
            series.Label.TextColor = TextColor;
            series.Label.Font = ValueText;
            series.Label.EnableAntialiasing = DefaultBoolean.True;
            ((BarSeriesLabel)series.Label).Position = BarSeriesLabelPosition.Top;
            series.Label.LineVisibility = DefaultBoolean.False;
            ((BarSeriesView)series.View).BarWidth = 0.6;
            ((BarSeriesView)series.View).FillStyle.FillMode = FillMode.Solid;
        }

        // A chart without points shows its empty text instead of bare axes.
        if (series.Points.Count > 0)
        {
            chart.Series.Add(series);
        }

        chart.Legend.Visibility = circular ? DefaultBoolean.True : DefaultBoolean.False;
        if (chart.Diagram is XYDiagram diagram)
        {
            diagram.DefaultPane.BorderVisible = false;
            diagram.AxisX.GridLines.Visible = false;
            diagram.AxisX.Tickmarks.Visible = false;
            diagram.AxisX.Tickmarks.MinorVisible = false;
            diagram.AxisX.Color = Gridline;
            diagram.AxisX.Label.TextColor = MutedText;
            diagram.AxisX.Label.Font = AxisText;
            diagram.AxisX.Label.EnableAntialiasing = DefaultBoolean.True;
            diagram.AxisY.Color = Color.Transparent;
            diagram.AxisY.GridLines.Color = Gridline;
            diagram.AxisY.Tickmarks.Visible = false;
            diagram.AxisY.Tickmarks.MinorVisible = false;
            diagram.AxisY.Label.TextColor = MutedText;
            diagram.AxisY.Label.Font = AxisText;
            diagram.AxisY.Label.EnableAntialiasing = DefaultBoolean.True;
            // Counts are whole numbers: the axis must not show 0,3 or 2,7.
            var highest = series.Points.Cast<SeriesPoint>().Select(p => p.Values[0]).DefaultIfEmpty(0).Max();
            diagram.AxisY.NumericScaleOptions.AutoGrid = false;
            diagram.AxisY.NumericScaleOptions.GridSpacing = Math.Max(1, Math.Ceiling(highest / 5));
            diagram.AxisY.Label.TextPattern = "{V:0}";
        }
    }

    private static void DrawSquareMarker(object? sender, CustomDrawSeriesPointEventArgs e)
    {
        var size = e.LegendMarkerSize.IsEmpty ? new Size(12, 12) : e.LegendMarkerSize;
        var marker = new Bitmap(size.Width, size.Height);
        using (var graphics = Graphics.FromImage(marker))
        using (var brush = new SolidBrush(e.SeriesPoint.Color))
        {
            graphics.FillRectangle(brush, 0, 0, size.Width, size.Height);
        }

        e.LegendMarkerImage = marker;
        e.DisposeLegendMarkerImage = true;
    }
}
