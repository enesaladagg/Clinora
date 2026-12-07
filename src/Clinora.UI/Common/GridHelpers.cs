using DevExpress.XtraEditors;
using DevExpress.XtraGrid.Views.Base;
using DevExpress.XtraGrid.Views.Grid;

namespace Clinora.UI.Common;

internal static class GridHelpers
{
    /// <summary>Shows enum captions and local times in every view that shares the handler.</summary>
    public static void TranslateCells(params GridView[] views)
    {
        foreach (var view in views)
        {
            view.CustomColumnDisplayText += OnDisplayText;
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

    private static void OnDisplayText(object sender, CustomColumnDisplayTextEventArgs e)
    {
        if (Captions.CellText(e.Value) is { } text)
        {
            e.DisplayText = text;
        }
    }
}
