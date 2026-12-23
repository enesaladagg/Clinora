using Clinora.Business.Security;
using Clinora.Business.Services;
using Clinora.Entities.Common;
using Clinora.Entities.Enums;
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
    private readonly IAppointmentService _appointments;
    private readonly Guid? _doctorId;
    private readonly bool _reviewsAi;
    private Guid? _pendingPatient;
    private bool _opened;
    private readonly CardFrame _dailyCard;
    private readonly CardFrame _splitCard;
    private readonly CardFrame _plansCard;
    private readonly CardFrame _ratesCard;
    private readonly CardFrame _todayCard;
    private readonly Meter _occupancy;
    private readonly Meter _completion;
    private readonly Meter _attendance;

    public DashboardModule(
        IDashboardService dashboard,
        IAiReportService aiReports,
        IAppointmentService appointments,
        IUserSessionContext session,
        ExceptionPresenter presenter)
    {
        _dashboard = dashboard;
        _aiReports = aiReports;
        _appointments = appointments;
        _doctorId = session.Current?.DoctorId;
        _reviewsAi = session.Has(Permission.UseAi);
        InitializeComponent();
        Attach(presenter);

        // Calm white cards on a light canvas; colour is kept for the icon and for warnings.
        layoutMain.BackColor = ClinoraTheme.Canvas;
        // Each figure has its own hue, so the row reads as five things rather than one colour.
        StyleCard(kpiPatients, "patients", ClinoraTheme.Primary);
        StyleCard(kpiToday, "calendar", ClinoraTheme.Sky);
        StyleCard(kpiPeriod, "dashboard", ClinoraTheme.Violet);
        StyleCard(kpiPlans, "clipboard", ClinoraTheme.Amber);
        StyleCard(kpiNoShow, "ban", ClinoraTheme.Coral);

        _occupancy = Gauge(gaugeOccupancy, ClinoraTheme.Primary);
        _completion = Gauge(gaugeCompletion, ClinoraTheme.Emerald);
        _attendance = Gauge(gaugeAttendance, ClinoraTheme.Sky);
        foreach (var label in new[] { labelOccupancy, labelCompletion, labelAttendance })
        {
            ClinoraTheme.Use(label.Appearance, ClinoraTheme.Meta, ClinoraTheme.Muted);
            label.Appearance.TextOptions.HAlignment = HorzAlignment.Center;
        }

        tableRates.BackColor = ClinoraTheme.Surface;
        _dailyCard = CardFrame.Wrap(itemChartDaily, "Günlük randevu sayısı");
        _splitCard = CardFrame.Wrap(itemChartDepartments, "Bölümlere göre randevu");
        _plansCard = CardFrame.Wrap(itemChartPlans, "Tedavi planı durumları");
        _ratesCard = CardFrame.Wrap(itemRates, "Dönem oranları");
        _todayCard = CardFrame.Wrap(itemGridToday, "Bugünkü randevular");
        gridToday.LookAndFeel.UseDefaultLookAndFeel = true;
        viewToday.BorderStyle = BorderStyles.NoBorder;
        ShowTodayCard();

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
        btnAiPending.Click += (_, _) => OpenPendingReports();
        // Only someone who can approve analyses is reminded of them.
        itemBtnAiPending.Visibility = _reviewsAi
            ? DevExpress.XtraLayout.Utils.LayoutVisibility.Always
            : DevExpress.XtraLayout.Utils.LayoutVisibility.Never;
    }

    /// <summary>Today's visits beside the chart; a double click continues on the full list.</summary>
    private void ShowTodayCard()
    {
        GridHelpers.TranslateCells(viewToday);
        viewToday.Tag = "Bugün için randevu yok.";
        viewToday.DoubleClick += (_, _) => (FindForm() as MainForm)?.OpenModule("today");
        gridToday.ToolTipController = null;
    }

    private sealed record TodayVisit(string Time, string PatientName, AppointmentStatus Status);

    private async Task LoadTodayAsync(CancellationToken cancellationToken)
    {
        var from = ClinicTime.ToUtc(ClinicTime.Today(TimeProvider.System), TimeOnly.MinValue);
        var visits = await _appointments.GetCalendarAsync(
            from, from.AddDays(1), _doctorId is { } doctor ? [doctor] : null, cancellationToken);
        var rows = visits
            .Where(a => a.Status != AppointmentStatus.Cancelled)
            .OrderBy(a => a.StartAt)
            .Select(a => new TodayVisit(ClinicTime.ToLocal(a.StartAt).ToString("HH:mm"), a.PatientName, a.Status))
            .ToList();
        gridToday.DataSource = rows;
        // The card shows only the next few; the number says how many are still to come.
        var open = rows.Count(r => r.Status is AppointmentStatus.Scheduled or AppointmentStatus.Confirmed or AppointmentStatus.CheckedIn);
        _todayCard.Title = open == 0 ? "Bugünkü randevular" : $"Bugünkü randevular · {open} açık";
        // The next open visit is what the reader looks for first.
        var next = rows.FindIndex(r => r.Status is AppointmentStatus.Scheduled or AppointmentStatus.Confirmed or AppointmentStatus.CheckedIn);
        if (next >= 0)
        {
            viewToday.FocusedRowHandle = next;
            viewToday.ShowFrom(next);
        }
    }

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
        if (dateFrom.ContainsFocus && !_opened)
        {
            gridToday.Select();
        }

        _opened = true;
        await LoadTodayAsync(cancellationToken);
        if (_reviewsAi)
        {
            ShowPending(await _aiReports.GetPendingAsync(cancellationToken));
        }
    }

    private void ShowPending(AiPendingSummary pending)
    {
        _pendingPatient = pending.PatientId;
        btnAiPending.Enabled = pending.Count > 0;
        // A reminder only appears when there is something to do.
        itemBtnAiPending.Visibility = pending.Count > 0
            ? DevExpress.XtraLayout.Utils.LayoutVisibility.Always
            : DevExpress.XtraLayout.Utils.LayoutVisibility.Never;
        btnAiPending.Text = pending.Count == 0
            ? "Onay bekleyen AI raporu yok"
            : $"{pending.Count} AI raporu onay bekliyor"
                + (pending.HighRiskCount > 0 ? $" · {pending.HighRiskCount} yüksek riskli" : string.Empty);
        btnAiPending.Appearance.ForeColor = pending.HighRiskCount > 0 ? ClinoraTheme.Coral : Color.Empty;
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
        labelOccupancy.Text = mine ? "Doluluğum" : "Doluluk";
        _ratesCard.Title = mine ? "Dönem oranlarım" : "Dönem oranları";
        Fill(kpiNoShow, $"%{snapshot.NoShowPercent}", "Randevuya gelmeme", snapshot.NoShowPercent > 10);

        _occupancy.Show(snapshot.HasWorkingHours ? snapshot.OccupancyPercent : null);
        _completion.Show(snapshot.HasClosedPlans ? snapshot.PlanCompletionPercent : null);
        _attendance.Show(snapshot.HasSessions ? snapshot.SessionAttendancePercent : null);

        _dailyCard.Title = mine ? "Günlük randevularım" : "Günlük randevu sayısı";
        Plot(chartDaily, ViewType.Bar,
            (snapshot.PeriodAppointments == 0 ? [] : snapshot.ByDay).Select(d => (d.Date.ToString("dd.MM", TurkishText.Culture), d.Count, ClinoraTheme.Primary)));
        if (mine)
        {
            _splitCard.Title = "Randevu türlerim";
            Plot(chartDepartments, ViewType.Doughnut,
                (snapshot.ByType ?? []).Select((t, i) => (Captions.Of(t.Type), t.Count, ClinoraTheme.Categorical[i % ClinoraTheme.Categorical.Length])));
        }
        else
        {
            _splitCard.Title = "Bölümlere göre randevu";
            Plot(chartDepartments, ViewType.Doughnut,
                snapshot.ByDepartment.Select((d, i) => (d.Name, d.Count,
                    // The same colour as the line under the doctor's name in the calendar.
                    d.ColorArgb is { } argb ? ClinoraTheme.DepartmentColor(argb) : ClinoraTheme.Categorical[i % ClinoraTheme.Categorical.Length])));
        }

        _plansCard.Title = mine ? "Dönemdeki planlarım" : "Dönemdeki tedavi planları";
        Plot(chartPlans, ViewType.Bar,
            snapshot.TherapyPlanStatuses.Select(s => (Captions.Of(s.Status), s.Count, StatusTones.Strong(s.Status))));
    }

    private static void StyleCard(KpiCard card, string icon, Color accent)
    {
        card.IconShape = icon;
        card.Accent = accent;
    }

    private static void Fill(KpiCard card, string value, string caption, bool alert = false)
    {
        card.Value = value;
        card.Caption = caption;
        card.Alert = alert;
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
        ring.AppearanceRangeBar.BackgroundBrush = new SolidBrushObject(ClinoraTheme.Border);
        ring.AppearanceRangeBar.ContentBrush = new SolidBrushObject(color);

        var label = gauge.AddLabel();
        label.Position = center;
        label.Size = new SizeF(150F, 70F);
        label.AppearanceText.Font = new Font("Segoe UI Semibold", 30F);
        label.AppearanceText.TextBrush = new SolidBrushObject(ClinoraTheme.Ink);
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
    private static readonly Font ChartText = ClinoraTheme.Body;
    private static readonly Font AxisText = ClinoraTheme.Meta;
    private static readonly Font ValueText = ClinoraTheme.MetaStrong;

    private static void Plot(ChartControl chart, ViewType type, IEnumerable<(string Argument, int Value, Color Color)> points)
    {
        // Keep titles and axis labels; adaptive layout would hide them in a compact dashboard.
        chart.AutoLayout = false;
        chart.BackColor = Color.White;
        chart.BorderOptions.Visibility = DefaultBoolean.False;
        chart.Padding.All = 0;
        chart.CrosshairEnabled = DefaultBoolean.False;
        chart.ToolTipEnabled = DefaultBoolean.True;
        chart.Series.Clear();
        chart.Titles.Clear();
        chart.EmptyChartText.Text = "Bu aralıkta gösterilecek veri yok";
        chart.EmptyChartText.TextColor = ClinoraTheme.Muted;
        chart.EmptyChartText.Font = ClinoraTheme.Body;

        // Arguments are captions: "07.11" must not be read as a date.
        var series = new Series("Değer", type) { ArgumentScaleType = ScaleType.Qualitative };
        foreach (var (argument, value, color) in points)
        {
            series.Points.Add(new SeriesPoint(argument, value) { Color = color });
        }

        var circular = type == ViewType.Doughnut;
        series.ToolTipPointPattern = circular ? "{A}: {V} ({VP:%0})" : "{A}: {V}";
        if (circular)
        {
            // Shares read better than raw counts; the legend sits beside the ring.
            series.LabelsVisibility = DefaultBoolean.True;
            series.Label.TextPattern = "{VP:%0}";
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
            chart.Legend.TextColor = ClinoraTheme.Ink;
            chart.Legend.Font = ChartText;
            chart.Legend.EnableAntialiasing = DefaultBoolean.True;
            chart.Legend.VerticalIndent = 2;
            // One column, also in a small window: a second one would leave no room for the ring.
            chart.Legend.Direction = LegendDirection.TopToBottom;
            chart.Legend.MaxVerticalPercentage = 100;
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
            series.Label.TextColor = ClinoraTheme.Ink;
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
            diagram.AxisX.Color = ClinoraTheme.Gridline;
            diagram.AxisX.Label.ResolveOverlappingOptions.AllowStagger = series.Points.Count <= 8;
            // A few named bars must all be named; a long row of dates may skip some.
            diagram.AxisX.Label.ResolveOverlappingOptions.AllowHide = series.Points.Count > 8;
            diagram.AxisX.Label.ResolveOverlappingOptions.AllowRotate = false;
            diagram.AxisX.Label.MaxWidth = chart.LogicalToDeviceUnits(78);
            diagram.AxisX.Label.TextAlignment = StringAlignment.Center;
            diagram.AxisX.Label.TextColor = ClinoraTheme.Muted;
            diagram.AxisX.Label.Font = AxisText;
            diagram.AxisX.Label.EnableAntialiasing = DefaultBoolean.True;
            diagram.AxisY.Color = Color.Transparent;
            diagram.AxisY.GridLines.Color = ClinoraTheme.Gridline;
            diagram.AxisY.Tickmarks.Visible = false;
            diagram.AxisY.Tickmarks.MinorVisible = false;
            diagram.AxisY.Label.TextColor = ClinoraTheme.Muted;
            diagram.AxisY.Label.Font = AxisText;
            diagram.AxisY.Label.EnableAntialiasing = DefaultBoolean.True;
            // Counts are whole numbers: the axis must not show 0,3 or 2,7.
            var highest = series.Points.Cast<SeriesPoint>().Select(p => p.Values[0]).DefaultIfEmpty(0).Max();
            diagram.AxisY.NumericScaleOptions.AutoGrid = false;
            diagram.AxisY.NumericScaleOptions.GridSpacing = NiceStep(highest);
            diagram.AxisY.Label.TextPattern = "{V:0}";
        }
    }

    /// <summary>1, 2, 5, 10, 20 …: the steps people expect on an axis.</summary>
    private static double NiceStep(double highest)
    {
        var raw = Math.Max(1, highest / 5);
        var power = Math.Pow(10, Math.Floor(Math.Log10(raw)));
        return new[] { 1, 2, 5, 10 }.Select(f => f * power).First(s => s >= raw);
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
