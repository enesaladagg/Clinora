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

    /// <summary>Draws a percentage column as a bar with the number on it.</summary>
    public static void ShowAsProgress(params GridColumn[] columns)
    {
        foreach (var column in columns)
        {
            var bar = new RepositoryItemProgressBar { Minimum = 0, Maximum = 100, ShowTitle = true, PercentView = true };
            column.View.GridControl.RepositoryItems.Add(bar);
            column.ColumnEdit = bar;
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
