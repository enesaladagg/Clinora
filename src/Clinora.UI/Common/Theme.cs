using DevExpress.LookAndFeel;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;

namespace Clinora.UI.Common;

/// <summary>
/// The application's visual language in one place: a restrained palette, calm grids and one
/// primary action per screen. Applied to every module and dialog when it loads.
/// </summary>
internal static class Theme
{
    public static readonly Color Primary = Color.FromArgb(11, 95, 179);
    public static readonly Color PrimaryDark = Color.FromArgb(8, 74, 140);
    public static readonly Color Teal = Color.FromArgb(14, 147, 132);
    public static readonly Color Amber = Color.FromArgb(217, 119, 6);
    public static readonly Color Violet = Color.FromArgb(124, 58, 237);
    public static readonly Color Rose = Color.FromArgb(225, 29, 72);
    public static readonly Color Green = Color.FromArgb(46, 125, 50);
    public static readonly Color Slate = Color.FromArgb(100, 116, 139);

    public static readonly Color Canvas = Color.FromArgb(245, 247, 250);
    public static readonly Color Border = Color.FromArgb(227, 232, 239);
    public static readonly Color Gridline = Color.FromArgb(238, 241, 245);
    public static readonly Color Text = Color.FromArgb(31, 41, 55);
    public static readonly Color Muted = Color.FromArgb(107, 114, 128);
    public static readonly Color RowFocus = Color.FromArgb(232, 241, 251);

    /// <summary>Distinct hues for categories, so neighbouring slices never look alike.</summary>
    public static readonly Color[] Categorical = [Primary, Teal, Amber, Violet, Rose, Slate];

    // The one action a screen is mostly opened for; everything else stays secondary.
    private static readonly HashSet<string> PrimaryButtons =
        ["btnNew", "btnSave", "btnSignIn", "btnCheckIn", "btnAiApply", "btnSaveContact"];

    public static string Hex(Color color) => $"#{color.R:X2}{color.G:X2}{color.B:X2}";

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
                case SimpleButton button when PrimaryButtons.Contains(button.Name):
                    StylePrimary(button);
                    break;
            }

            Apply(child);
        }
    }

    private static void StyleGrid(GridView view, Control owner)
    {
        // Horizontal rules only, a little more height and a quiet header read like a modern table.
        view.OptionsView.ShowIndicator = false;
        view.OptionsView.ShowVerticalLines = DevExpress.Utils.DefaultBoolean.False;
        view.RowHeight = owner.LogicalToDeviceUnits(30);
        view.Appearance.HeaderPanel.Font = new Font("Segoe UI Semibold", DevExpress.Utils.AppearanceObject.DefaultFont.Size);
        view.Appearance.HeaderPanel.ForeColor = Muted;
        view.Appearance.HeaderPanel.Options.UseFont = true;
        view.Appearance.HeaderPanel.Options.UseForeColor = true;
        view.Appearance.HorzLine.BackColor = Gridline;
        view.Appearance.HorzLine.Options.UseBackColor = true;
        view.OptionsSelection.EnableAppearanceFocusedCell = false;
        foreach (var appearance in new[] { view.Appearance.FocusedRow, view.Appearance.HideSelectionRow, view.Appearance.SelectedRow })
        {
            appearance.BackColor = RowFocus;
            appearance.ForeColor = Text;
            appearance.Options.UseBackColor = true;
            appearance.Options.UseForeColor = true;
        }
    }

    private static void StylePrimary(SimpleButton button)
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
        button.Appearance.BackColor = on ? DXSkinColors.FillColors.Primary : Color.Empty;
        button.Appearance.ForeColor = on ? Color.White : Color.Empty;
        button.Appearance.Options.UseBackColor = on;
        button.Appearance.Options.UseForeColor = on;
        button.AppearanceHovered.BackColor = PrimaryDark;
        button.AppearanceHovered.ForeColor = Color.White;
        button.AppearanceHovered.Options.UseBackColor = on;
        button.AppearanceHovered.Options.UseForeColor = on;
        Icons.Recolor(button, on ? "#FFFFFF" : Hex(Slate));
    }
}
