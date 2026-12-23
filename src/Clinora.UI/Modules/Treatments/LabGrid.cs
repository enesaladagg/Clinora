using Clinora.UI.Common;
using DevExpress.Utils;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Grid;

namespace Clinora.UI.Modules.Treatments;

internal static class LabGrid
{
    /// <summary>Writes values outside their limits in bold red, so they are found without reading every line.</summary>
    public static void Emphasize(GridView view, GridColumn value)
    {
        value.DisplayFormat.FormatType = FormatType.Numeric;
        value.DisplayFormat.FormatString = "0.##";
        value.AppearanceCell.TextOptions.HAlignment = HorzAlignment.Far;
        value.AppearanceHeader.TextOptions.HAlignment = HorzAlignment.Far;
        view.RowCellStyle += (_, e) =>
        {
            if (e.Column == value && view.GetRow(e.RowHandle) is LabRow { IsAbnormal: true })
            {
                e.Appearance.ForeColor = Tone.Danger.Fore;
                e.Appearance.FontStyleDelta = FontStyle.Bold;
            }
        };
    }
}
