using DevExpress.Utils.Menu;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraLayout;

namespace Clinora.UI.Common;

/// <summary>Adds the same search box and export menu to the right end of every list's toolbar.</summary>
internal static class ListToolbar
{
    public static void Attach(LayoutControl layout, GridView view, string title, bool search = true)
    {
        var root = layout.Root;
        var columns = root.OptionsTableLayoutGroup.ColumnDefinitions;
        layout.BeginUpdate();
        try
        {
            // The filter row with its little "ABC" marks is replaced by one search box over all columns.
            view.OptionsView.ShowAutoFilterRow = false;
            if (search)
            {
                var box = new SearchControl { Name = "searchList", Client = view.GridControl, StyleController = layout };
                box.Properties.NullValuePrompt = "Listede ara";
                box.Properties.FindDelay = 250;
                box.AccessibleName = "Listede ara";
                Add(box, 210);
            }

            var menu = new DXPopupMenu();
            menu.Items.Add(new DXMenuItem("PDF olarak kaydet", (_, _) => GridExport.ToPdf(view, title)));
            menu.Items.Add(new DXMenuItem("Excel olarak kaydet", (_, _) => GridExport.ToExcel(view, title)));
            var export = new DropDownButton
            {
                Name = "btnExport",
                Text = "Dışa Aktar",
                DropDownControl = menu,
                DropDownArrowStyle = DropDownArrowStyle.Show,
                StyleController = layout,
            };
            export.ImageOptions.SvgImage = Icons.Get("export", ClinoraTheme.Slate);
            export.ImageOptions.SvgImageSize = new Size(16, 16);
            export.ImageOptions.ImageToTextAlignment = ImageAlignToText.LeftCenter;
            export.ImageOptions.ImageToTextIndent = 6;
            Add(export, 136);
        }
        finally
        {
            layout.EndUpdate();
        }

        void Add(Control control, int width)
        {
            columns.Add(new ColumnDefinition { SizeType = SizeType.Absolute, Width = width });
            foreach (var wide in root.Items.OfType<BaseLayoutItem>().Where(i => i.OptionsTableLayoutItem.RowIndex > 0))
            {
                wide.OptionsTableLayoutItem.ColumnSpan = columns.Count;
            }

            var item = root.AddItem();
            item.Control = control;
            item.TextVisible = false;
            item.OptionsTableLayoutItem.RowIndex = 0;
            item.OptionsTableLayoutItem.ColumnIndex = columns.Count - 1;
        }
    }
}
