using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Repository;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Base;
using DevExpress.XtraGrid.Views.Grid;

namespace Clinora.UI.Common;

internal static class GridHelpers
{
    /// <summary>Shows enum captions, local times and status colours in the given views.</summary>
    public static void TranslateCells(params GridView[] views)
    {
        foreach (var view in views)
        {
            view.CustomColumnDisplayText += OnDisplayText;
            view.RowCellStyle += OnCellStyle;
        }

        ShowEmptyText(views);
    }

    /// <summary>
    /// Says that a list is empty instead of leaving a blank area. A view's Tag may hold a more
    /// helpful sentence. Editable grids already invite the user with their new row.
    /// </summary>
    public static void ShowEmptyText(params GridView[] views)
    {
        foreach (var view in views.Where(v => v.OptionsView.NewItemRowPosition == NewItemRowPosition.None))
        {
            view.CustomDrawEmptyForeground += OnEmptyList;
        }
    }

    private static readonly Color ProgressFill = Color.FromArgb(187, 222, 251);

    /// <summary>Draws a percentage column as a pale bar with the dark number on it, readable at any value.</summary>
    public static void ShowAsProgress(params GridColumn[] columns)
    {
        foreach (var column in columns)
        {
            ((GridView)column.View).CustomDrawCell += (_, e) =>
            {
                if (e.Column != column || e.CellValue is not int percent)
                {
                    return;
                }

                var bounds = e.Bounds;
                bounds.Inflate(-2, -3);
                e.Cache.FillRectangle(e.Appearance.GetBackBrush(e.Cache), e.Bounds);
                var filled = bounds with { Width = bounds.Width * Math.Clamp(percent, 0, 100) / 100 };
                e.Cache.FillRectangle(ProgressFill, filled);
                e.Appearance.ForeColor = StatusColors.Text;
                e.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;
                e.Appearance.DrawString(e.Cache, $"%{percent}", bounds);
                e.Handled = true;
            };
        }
    }

    /// <summary>Turkish prompt of the row that adds a new record.</summary>
    public static void PromptForNewRows(params GridView[] views)
    {
        foreach (var view in views)
        {
            view.NewItemRowText = "Yeni kayıt eklemek için buraya tıklayın";
        }
    }

    public static TRow? Focused<TRow>(this GridView view)
        where TRow : class
        => view.FocusedRowHandle >= 0 ? view.GetRow(view.FocusedRowHandle) as TRow : null;

    /// <summary>Writes a half edited cell into the bound list before it is read.</summary>
    public static void Commit(this GridView view)
    {
        view.CloseEditor();
        view.UpdateCurrentRow();
    }

    public static bool Confirm(Control owner, string question)
        => XtraMessageBox.Show(
            owner.FindForm(), question, "Onay", MessageBoxButtons.YesNo, MessageBoxIcon.Question,
            MessageBoxDefaultButton.Button2) == DialogResult.Yes;

    private static void OnCellStyle(object sender, RowCellStyleEventArgs e)
    {
        if (StatusColors.Of(e.CellValue) is { } color)
        {
            e.Appearance.BackColor = color;
            e.Appearance.ForeColor = StatusColors.Text;
        }
    }

    private static void OnEmptyList(object sender, CustomDrawEventArgs e)
    {
        if (sender is not GridView { RowCount: 0 } view)
        {
            return;
        }

        using var centered = new StringFormat { Alignment = StringAlignment.Center };
        var area = new Rectangle(e.Bounds.X, e.Bounds.Y + e.Bounds.Height / 5, e.Bounds.Width, e.Bounds.Height);
        e.Cache.DrawString(view.Tag as string ?? "Kayıt yok", e.Appearance.GetFont(), Brushes.Gray, area, centered);
    }

    private static void OnDisplayText(object sender, CustomColumnDisplayTextEventArgs e)
    {
        if (Captions.CellText(e.Value) is { } text)
        {
            e.DisplayText = text;
        }
    }
}
