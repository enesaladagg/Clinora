using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Repository;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Base;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraGrid.Views.Grid.ViewInfo;

namespace Clinora.UI.Common;

internal static class GridHelpers
{
    /// <summary>Shows enum captions, local times and status pills in the given views.</summary>
    public static void TranslateCells(params GridView[] views)
    {
        foreach (var view in views)
        {
            view.CustomColumnDisplayText += OnDisplayText;
            view.CustomDrawCell += OnDrawStatus;
        }

        ShowEmptyText(views);
    }

    /// <summary>Scrolls so that the row is near the top, but never past the end: that would leave the list half blank.</summary>
    public static void ShowFrom(this GridView view, int row)
    {
        if (view.GetViewInfo() is GridViewInfo { RowsInfo.Count: > 0 } info)
        {
            var fitting = info.ViewRects.Rows.Height / Math.Max(1, info.RowsInfo[0].TotalBounds.Height);
            view.TopRowIndex = Math.Max(0, Math.Min(row, view.RowCount - fitting));
            return;
        }

        // A grid that was never drawn does not know its row heights yet; it is asked again after the first drawing.
        var grid = view.GridControl;
        grid.Paint += OnFirstPaint;

        void OnFirstPaint(object? sender, PaintEventArgs e)
        {
            grid.Paint -= OnFirstPaint;
            grid.BeginInvoke(() =>
            {
                if (view.RowCount > 0)
                {
                    view.ShowFrom(row);
                }
            });
        }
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

    /// <summary>Draws a percentage column as a slim bar with the number beside it.</summary>
    public static void ShowAsProgress(params GridColumn[] columns)
    {
        foreach (var column in columns)
        {
            var view = (GridView)column.View;
            view.CustomDrawCell += (_, e) =>
            {
                if (e.Column != column || e.CellValue is not int percent)
                {
                    return;
                }

                var owner = view.GridControl;
                var track = new Rectangle(
                    e.Bounds.X + owner.LogicalToDeviceUnits(6), e.Bounds.Y + (e.Bounds.Height - owner.LogicalToDeviceUnits(6)) / 2,
                    Math.Max(1, e.Bounds.Width - owner.LogicalToDeviceUnits(58)), owner.LogicalToDeviceUnits(6));
                e.Cache.FillRectangle(e.Appearance.GetBackBrush(e.Cache), e.Bounds);
                BadgePainter.Fill(e.Cache, track, track.Height / 2F, ClinoraTheme.Border);
                var share = Math.Clamp(percent, 0, 100);
                if (share > 0)
                {
                    var filled = track with { Width = Math.Max(track.Height, track.Width * share / 100) };
                    BadgePainter.Fill(e.Cache, filled, track.Height / 2F, share == 100 ? ClinoraTheme.Emerald : ClinoraTheme.Primary);
                }

                var text = new Rectangle(track.Right + owner.LogicalToDeviceUnits(8), e.Bounds.Y, owner.LogicalToDeviceUnits(44), e.Bounds.Height);
                e.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Near;
                e.Appearance.DrawString(e.Cache, $"%{percent}", text);
                e.Handled = true;
            };
        }
    }

    /// <summary>Shows a yes/no column as a pill instead of a check box that looks editable.</summary>
    public static void ShowAsPill(GridColumn column, string yes, string no)
    {
        var view = (GridView)column.View;
        column.ColumnEdit = new RepositoryItemTextEdit();
        column.AppearanceHeader.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Near;
        view.CustomColumnDisplayText += (_, e) =>
        {
            if (e.Column == column && e.Value is bool on)
            {
                e.DisplayText = on ? yes : no;
            }
        };
        view.CustomDrawCell += (_, e) =>
        {
            if (e.Column == column && e.CellValue is bool on)
            {
                e.Cache.FillRectangle(e.Appearance.GetBackBrush(e.Cache), e.Bounds);
                BadgePainter.DrawPill(
                    e.Cache, e.Bounds, on ? yes : no, on ? Tone.Success : Tone.Neutral, ClinoraTheme.MetaStrong, view.GridControl);
                e.Handled = true;
            }
        };
    }

    /// <summary>Hides the middle of an identity number in lists; the full number is on the patient card.</summary>
    public static void MaskIdentity(GridColumn column)
        => ((GridView)column.View).CustomColumnDisplayText += (_, e) =>
        {
            if (e.Column == column && e.Value is string { Length: 11 } number)
            {
                e.DisplayText = $"{number[..3]}••••••{number[^2..]}";
            }
        };

    /// <summary>Turkish prompt of the row that adds a new record.</summary>
    public static void PromptForNewRows(params GridView[] views)
    {
        foreach (var view in views)
        {
            view.OptionsView.NewItemRowPosition = NewItemRowPosition.Top;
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

    private static void OnDrawStatus(object sender, RowCellCustomDrawEventArgs e)
    {
        if (StatusTones.Of(e.CellValue) is not { } tone || sender is not GridView view)
        {
            return;
        }

        e.Cache.FillRectangle(e.Appearance.GetBackBrush(e.Cache), e.Bounds);
        BadgePainter.DrawPill(e.Cache, e.Bounds, e.DisplayText, tone, ClinoraTheme.MetaStrong, view.GridControl);
        e.Handled = true;
    }

    private static void OnEmptyList(object sender, CustomDrawEventArgs e)
    {
        if (sender is not GridView { RowCount: 0 } view)
        {
            return;
        }

        var grid = view.GridControl;
        var busy = FindModule(grid) is { IsBusy: true };
        var size = grid.LogicalToDeviceUnits(40);
        var top = e.Bounds.Y + Math.Max(grid.LogicalToDeviceUnits(12), (e.Bounds.Height - size * 3) / 3);
        if (!busy && e.Bounds.Height > size * 3)
        {
            e.Cache.DrawSvgImage(
                Icons.Get("inbox", Color.FromArgb(148, 163, 184)),
                new Rectangle(e.Bounds.X + (e.Bounds.Width - size) / 2, top, size, size), null);
            top += size + grid.LogicalToDeviceUnits(10);
        }

        using var centered = new StringFormat { Alignment = StringAlignment.Center };
        var area = new Rectangle(e.Bounds.X, top, e.Bounds.Width, e.Bounds.Bottom - top);
        e.Cache.DrawString(
            busy ? "Veriler yükleniyor…" : view.Tag as string ?? "Kayıt yok",
            ClinoraTheme.Body, e.Cache.GetSolidBrush(ClinoraTheme.Muted), area, centered);
    }

    private static BaseModuleControl? FindModule(Control? control)
    {
        while (control is not null and not BaseModuleControl)
        {
            control = control.Parent;
        }

        return control as BaseModuleControl;
    }

    private static void OnDisplayText(object sender, CustomColumnDisplayTextEventArgs e)
    {
        if (Captions.CellText(e.Value) is { } text)
        {
            e.DisplayText = text;
        }
    }
}
