using DevExpress.LookAndFeel;
using DevExpress.Skins;
using DevExpress.Utils;
using DevExpress.Utils.Svg;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraLayout;

namespace Clinora.UI.Theme;

/// <summary>
/// The Clinora design system: palette, type scale, spacing and the styles every screen shares.
/// Screens never pick a colour or font themselves; they ask for a token from here.
/// </summary>
internal static class ClinoraTheme
{
    private const string PaletteName = "Clinora";

    // Brand: the deep petrol between the green and the blue of the logo.
    public static readonly Color Primary = Color.FromArgb(14, 100, 112);
    public static readonly Color PrimaryHover = Color.FromArgb(11, 82, 92);
    public static readonly Color PrimaryPressed = Color.FromArgb(8, 65, 74);
    public static readonly Color PrimaryTint = Color.FromArgb(230, 242, 243);

    // Surfaces.
    public static readonly Color Canvas = Color.FromArgb(246, 248, 250);
    public static readonly Color Surface = Color.White;
    public static readonly Color Border = Color.FromArgb(228, 233, 240);
    public static readonly Color Gridline = Color.FromArgb(238, 242, 246);
    public static readonly Color RowHover = Color.FromArgb(248, 250, 252);
    public static readonly Color RowFocus = Color.FromArgb(211, 233, 235);

    // Text.
    public static readonly Color Ink = Color.FromArgb(15, 23, 42);
    public static readonly Color Text = Color.FromArgb(30, 41, 59);
    public static readonly Color Muted = Color.FromArgb(100, 116, 139);

    // Accents for icons and charts.
    public static readonly Color Emerald = Color.FromArgb(5, 122, 85);
    public static readonly Color Amber = Color.FromArgb(180, 83, 9);
    public static readonly Color Coral = Color.FromArgb(200, 50, 50);
    public static readonly Color Sky = Color.FromArgb(3, 105, 161);
    public static readonly Color Violet = Color.FromArgb(91, 75, 190);
    public static readonly Color Slate = Color.FromArgb(100, 116, 139);

    /// <summary>Distinct hues for categories, all dark enough to carry a white label.</summary>
    public static readonly Color[] Categorical = [Primary, Sky, Violet, Amber, Emerald, Slate];

    private const string Regular = "Segoe UI";
    private const string SemiBold = "Segoe UI Semibold";

    // Type scale.
    public static readonly Font Body = new(Regular, 9.75F);
    public static readonly Font BodyStrong = new(SemiBold, 9.75F);
    public static readonly Font Meta = new(Regular, 8.75F);
    public static readonly Font MetaStrong = new(SemiBold, 8.75F);
    public static readonly Font Section = new(SemiBold, 11.5F);
    public static readonly Font PageTitle = new(SemiBold, 18F);
    public static readonly Font DialogTitle = new(SemiBold, 15F);
    public static readonly Font Figure = new(SemiBold, 24F);

    /// <summary>Logical pixels; the space between a screen's edge and its content.</summary>
    public const int PageMargin = 16;

    /// <summary>Logical height of a table row.</summary>
    public const int RowHeight = 38;

    /// <summary>Logical height of buttons and single-line editors.</summary>
    public const int ControlHeight = 32;

    /// <summary>Logical height of a form row: the control and the gap below it.</summary>
    public const int RowSpacing = 42;

    // The one action a screen is mostly opened for; everything else stays secondary.
    private static readonly HashSet<string> PrimaryButtons =
    [
        "btnNew", "btnNewPlan", "btnSave", "btnSignIn", "btnCheckIn", "btnAiApply",
        "btnSaveContact", "btnChangePassword", "btnRetry",
    ];

    public static string Hex(Color color) => $"#{color.R:X2}{color.G:X2}{color.B:X2}";

    /// <summary>The colour chosen for a department, darkened where needed until white text on it is readable.</summary>
    public static Color DepartmentColor(int argb)
    {
        var color = Color.FromArgb(255, Color.FromArgb(argb));
        while (1.05 / (Luminance(color) + 0.05) < 4.5)
        {
            color = Color.FromArgb((int)(color.R * 0.94), (int)(color.G * 0.94), (int)(color.B * 0.94));
        }

        return color;

        static double Luminance(Color c) => (0.2126 * Channel(c.R)) + (0.7152 * Channel(c.G)) + (0.0722 * Channel(c.B));

        static double Channel(byte value)
        {
            var v = value / 255.0;
            return v <= 0.03928 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4);
        }
    }

    /// <summary>Loads the WXI skin with the Clinora colours and the default font. Runs once, before any window.</summary>
    public static void Initialize()
    {
        WindowsFormsSettings.DefaultFont = Body;
        WindowsFormsSettings.DefaultMenuFont = Body;
        WindowsFormsSettings.DefaultLookAndFeel.SetSkinStyle("WXI");

        var palette = new SvgPalette();
        void Set(string name, Color color) => palette.Colors.Add(new SvgColor(name, color));
        Set("Background 200", Surface);
        Set("Background 100", Color.FromArgb(251, 252, 253));
        Set("Background 0", Surface);
        Set("Background -100", Color.FromArgb(238, 242, 246));
        Set("Background -200", Border);
        Set("Foreground 100", Text);
        Set("Foreground 50", Color.FromArgb(148, 163, 184));
        Set("Foreground 25", Color.FromArgb(203, 213, 225));
        Set("Edit Background 0", Surface);
        Set("Edit Background -50", Canvas);
        Set("Edit Background -100", Color.FromArgb(240, 248, 249));
        Set("Edit Background -200", PrimaryTint);
        Set("Edit Background -300", Border);
        Set("Edit Foreground 100", Text);
        Set("Edit Foreground 50", Muted);
        Set("Edit Foreground 25", Color.FromArgb(203, 213, 225));
        Set("Line 100", Color.FromArgb(148, 163, 184));
        Set("Line 50", Color.FromArgb(203, 213, 225));
        Set("Line 25", Border);
        foreach (var group in new[] { "Primary", "Secondary" })
        {
            Set($"{group} Background 100", Color.FromArgb(190, 222, 226));
            Set($"{group} Background 0", Primary);
            Set($"{group} Background -100", PrimaryHover);
            Set($"{group} Background -200", PrimaryPressed);
            Set($"{group} Foreground 100", Color.White);
            Set($"{group} Foreground 25", Color.FromArgb(160, 200, 206));
        }

        Set("Red", Coral);
        Set("Green", Emerald);
        Set("Blue", Primary);
        Set("Yellow", Amber);
        Set("Purple", Violet);
        Set("Black", Text);
        Set("Gray", Color.FromArgb(203, 213, 225));
        Set("White", Color.White);

        CommonSkins.GetSkin(UserLookAndFeel.Default).CustomSvgPalettes
            .Add(new SvgPaletteKey(200, PaletteName), palette);

        UserLookAndFeel.Default.SetSkinStyle("WXI", PaletteName);
    }

    /// <summary>Styles every control below <paramref name="root"/>.</summary>
    public static void Apply(Control root)
    {
        foreach (Control child in root.Controls)
        {
            switch (child)
            {
                case GridControl grid:
                    foreach (var view in grid.ViewCollection.OfType<GridView>())
                    {
                        StyleGrid(view, grid);
                    }

                    break;
                case LayoutControl layout:
                    StyleGroups(layout);
                    Align(layout);
                    break;
                case PopupBaseEdit popup when popup.Properties.Buttons.All(b => b.Kind != ButtonPredefines.Combo):
                    // Without the arrow a list or a calendar looks like a plain text box.
                    popup.Properties.Buttons.Insert(0, new EditorButton(ButtonPredefines.Combo));
                    break;
                case SimpleButton button when PrimaryButtons.Contains(button.Name):
                    StylePrimary(button);
                    break;
            }

            Apply(child);
        }
    }

    /// <summary>Editors and buttons share one height and sit on the middle line of their row.</summary>
    private static void Align(LayoutControl layout)
    {
        var height = layout.LogicalToDeviceUnits(ControlHeight);
        // The right-click layout designer is a developer tool.
        layout.AllowCustomization = false;
        layout.BeginUpdate();
        foreach (var item in layout.Items.OfType<LayoutControlItem>())
        {
            item.ContentVertAlignment = VertAlignment.Center;
            item.AppearanceItemCaption.TextOptions.VAlignment = VertAlignment.Center;
            item.AppearanceItemCaption.Options.UseTextOptions = true;
            if (item.SizeConstraintsType == SizeConstraintsType.Default && item.TextLocation != Locations.Top
                && item.Control is SimpleButton or (BaseEdit and not (MemoEdit or CheckEdit or PictureEdit)))
            {
                if (item.Control is BaseEdit editor)
                {
                    editor.Properties.AutoHeight = false;
                }

                item.Control.MinimumSize = new Size(0, height);
                item.Control.MaximumSize = new Size(0, height);
                item.SizeConstraintsType = SizeConstraintsType.Custom;
                item.MinSize = new Size(1, height + layout.LogicalToDeviceUnits(4));
                item.MaxSize = new Size(0, height + layout.LogicalToDeviceUnits(4));
            }
        }

        layout.EndUpdate();
    }

    /// <summary>
    /// Gives the fixed rows of a table layout more air. Returns the pixels added to the outer table, so a
    /// dialog can grow by the same amount.
    /// </summary>
    public static int Relax(LayoutControl layout)
    {
        var low = layout.LogicalToDeviceUnits(26);
        var high = layout.LogicalToDeviceUnits(41);
        var target = layout.LogicalToDeviceUnits(RowSpacing);
        var added = 0;
        layout.BeginUpdate();
        added = RelaxGroup(layout.Root);
        layout.EndUpdate();
        return added;

        int RelaxGroup(LayoutControlGroup group)
        {
            var table = group.LayoutMode == DevExpress.XtraLayout.Utils.LayoutMode.Table;
            var rows = group.OptionsTableLayoutGroup.RowDefinitions;
            var extra = new Dictionary<int, int>();
            foreach (var child in group.Items.OfType<LayoutControlGroup>().ToList())
            {
                // A card that grew needs a taller row around it.
                var row = child.OptionsTableLayoutItem.RowIndex;
                extra[row] = Math.Max(extra.GetValueOrDefault(row), RelaxGroup(child));
            }

            if (!table)
            {
                return extra.Values.Sum();
            }

            var sum = 0;
            for (var i = 0; i < rows.Count; i++)
            {
                if (rows[i].SizeType != SizeType.Absolute)
                {
                    continue;
                }

                var before = (int)rows[i].Height;
                var after = before >= low && before < Math.Min(high, target) ? target : before;
                after += before >= high ? extra.GetValueOrDefault(i) : 0;
                rows[i].Height = after;
                sum += after - before;
            }

            return sum;
        }
    }

    // Card captions carry the structure of a screen, so they are a step stronger than field labels.
    private static void StyleGroups(LayoutControl layout)
    {
        foreach (var group in layout.Items.OfType<LayoutControlGroup>()
                     .Where(g => g.GroupBordersVisible && g.TextVisible))
        {
            Use(group.AppearanceGroup, Section, Ink);
        }
    }

    public static void Use(AppearanceObject appearance, Font font, Color color)
    {
        appearance.Font = font;
        appearance.ForeColor = color;
        appearance.Options.UseFont = true;
        appearance.Options.UseForeColor = true;
    }

    private static void StyleGrid(GridView view, Control owner)
    {
        // Horizontal rules only, generous rows and a quiet header read like a modern table.
        view.OptionsView.ShowIndicator = false;
        view.OptionsView.ShowVerticalLines = DefaultBoolean.False;
        view.OptionsView.EnableAppearanceEvenRow = false;
        view.RowHeight = owner.LogicalToDeviceUnits(RowHeight);
        view.ColumnPanelRowHeight = owner.LogicalToDeviceUnits(RowHeight);
        Use(view.Appearance.HeaderPanel, MetaStrong, Muted);
        view.Appearance.HorzLine.BackColor = Gridline;
        view.Appearance.HorzLine.Options.UseBackColor = true;
        view.OptionsSelection.EnableAppearanceFocusedCell = false;
        view.OptionsSelection.EnableAppearanceHotTrackedRow = DefaultBoolean.True;
        view.Appearance.HotTrackedRow.BackColor = RowHover;
        view.Appearance.HotTrackedRow.Options.UseBackColor = true;
        view.FocusRectStyle = DrawFocusRectStyle.None;
        foreach (var appearance in new[] { view.Appearance.FocusedRow, view.Appearance.HideSelectionRow, view.Appearance.SelectedRow })
        {
            appearance.BackColor = RowFocus;
            appearance.ForeColor = Text;
            appearance.Options.UseBackColor = true;
            appearance.Options.UseForeColor = true;
        }
    }

    public static void StylePrimary(SimpleButton button)
    {
        // A disabled primary button must look disabled, so the filled style follows the Enabled state.
        Fill(button);
        button.EnabledChanged -= OnPrimaryEnabledChanged;
        button.EnabledChanged += OnPrimaryEnabledChanged;
    }

    private static void OnPrimaryEnabledChanged(object? sender, EventArgs e) => Fill((SimpleButton)sender!);

    private static void Fill(SimpleButton button)
    {
        var on = button.Enabled;
        Paint(button.Appearance, Primary, on);
        Paint(button.AppearanceHovered, PrimaryHover, on);
        Paint(button.AppearancePressed, PrimaryPressed, on);
        button.Appearance.Font = BodyStrong;
        button.Appearance.Options.UseFont = true;
        Icons.Recolor(button, on ? Color.White : Slate);
    }

    private static void Paint(AppearanceObject appearance, Color back, bool on)
    {
        appearance.BackColor = on ? back : Color.Empty;
        appearance.ForeColor = on ? Color.White : Color.Empty;
        appearance.Options.UseBackColor = on;
        appearance.Options.UseForeColor = on;
    }

    /// <summary>Marks one button of a small group, such as the calendar views, as the chosen one.</summary>
    public static void Choose(SimpleButton chosen, params SimpleButton[] group)
    {
        foreach (var button in group)
        {
            var on = button == chosen;
            button.Appearance.BackColor = on ? PrimaryTint : Color.Empty;
            button.Appearance.ForeColor = on ? Primary : Color.Empty;
            button.Appearance.Font = on ? BodyStrong : Body;
            button.Appearance.Options.UseBackColor = on;
            button.Appearance.Options.UseForeColor = on;
            button.Appearance.Options.UseFont = true;
        }
    }

    /// <summary>
    /// Puts a dialog's Save and Cancel side by side at the bottom right, at a fixed width.
    /// Only a row holding just these two moves.
    /// </summary>
    public static void ArrangeDialogButtons(LayoutControl layout)
    {
        var items = layout.Items.OfType<LayoutControlItem>().ToList();
        var save = items.FirstOrDefault(i => i.Control?.Name == "btnSave");
        var cancel = items.FirstOrDefault(i => i.Control?.Name == "btnCancel");
        if (save?.Parent is not { LayoutMode: DevExpress.XtraLayout.Utils.LayoutMode.Table } parent
            || cancel?.Parent != parent
            || save.OptionsTableLayoutItem.RowIndex != cancel.OptionsTableLayoutItem.RowIndex)
        {
            return;
        }

        // Everywhere the same order: leave first, the main action at the very end.
        var row = save.OptionsTableLayoutItem.RowIndex;
        if (save.OptionsTableLayoutItem.ColumnIndex < cancel.OptionsTableLayoutItem.ColumnIndex
            && save.OptionsTableLayoutItem.ColumnSpan == cancel.OptionsTableLayoutItem.ColumnSpan)
        {
            (save.OptionsTableLayoutItem.ColumnIndex, cancel.OptionsTableLayoutItem.ColumnIndex) =
                (cancel.OptionsTableLayoutItem.ColumnIndex, save.OptionsTableLayoutItem.ColumnIndex);
        }

        var shared = parent.Items.OfType<BaseLayoutItem>()
            .Where(i => i != save && i != cancel && i.OptionsTableLayoutItem.RowIndex == row);
        if (shared.Any())
        {
            return;
        }

        layout.BeginUpdate();
        try
        {
            var bar = parent.AddGroup();
            bar.Name = "groupDialogButtons";
            bar.GroupBordersVisible = false;
            bar.TextVisible = false;
            bar.Padding = new DevExpress.XtraLayout.Utils.Padding(0);
            bar.LayoutMode = DevExpress.XtraLayout.Utils.LayoutMode.Table;
            var table = bar.OptionsTableLayoutGroup;
            table.ColumnDefinitions.Clear();
            table.RowDefinitions.Clear();
            table.ColumnDefinitions.Add(new ColumnDefinition { SizeType = SizeType.Percent, Width = 100 });
            table.ColumnDefinitions.Add(new ColumnDefinition { SizeType = SizeType.Absolute, Width = 130 });
            table.ColumnDefinitions.Add(new ColumnDefinition { SizeType = SizeType.Absolute, Width = 150 });
            table.RowDefinitions.Add(new RowDefinition { SizeType = SizeType.Percent, Height = 100 });
            bar.OptionsTableLayoutItem.RowIndex = row;
            bar.OptionsTableLayoutItem.ColumnIndex = 0;
            bar.OptionsTableLayoutItem.ColumnSpan = parent.OptionsTableLayoutGroup.ColumnDefinitions.Count;

            parent.Remove(save);
            parent.Remove(cancel);
            bar.AddItem(save);
            bar.AddItem(cancel);
            save.OptionsTableLayoutItem.RowIndex = cancel.OptionsTableLayoutItem.RowIndex = 0;
            save.OptionsTableLayoutItem.ColumnSpan = cancel.OptionsTableLayoutItem.ColumnSpan = 1;
            cancel.OptionsTableLayoutItem.ColumnIndex = 1;
            save.OptionsTableLayoutItem.ColumnIndex = 2;
        }
        finally
        {
            layout.EndUpdate();
        }
    }
}
