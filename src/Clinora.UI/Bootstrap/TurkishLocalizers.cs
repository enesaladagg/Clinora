using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid.Localization;

namespace Clinora.UI.Bootstrap;

// DevExpress ships no Turkish resources; the strings users actually see are overridden here.

internal sealed class TurkishEditorsLocalizer : Localizer
{
    public override string GetLocalizedString(StringId id) => id switch
    {
        StringId.XtraMessageBoxOkButtonText => "Tamam",
        StringId.XtraMessageBoxCancelButtonText => "Vazgeç",
        StringId.XtraMessageBoxYesButtonText => "Evet",
        StringId.XtraMessageBoxNoButtonText => "Hayır",
        StringId.XtraMessageBoxRetryButtonText => "Tekrar Dene",
        StringId.DateEditToday => "Bugün",
        StringId.DateEditClear => "Temizle",
        StringId.OK => "Tamam",
        StringId.Cancel => "Vazgeç",
        _ => base.GetLocalizedString(id),
    };
}

internal sealed class TurkishGridLocalizer : GridLocalizer
{
    public override string GetLocalizedString(GridStringId id) => id switch
    {
        GridStringId.MenuColumnSortAscending => "Artan sırala",
        GridStringId.MenuColumnSortDescending => "Azalan sırala",
        GridStringId.MenuColumnClearSorting => "Sıralamayı temizle",
        GridStringId.MenuColumnFilterEditor => "Filtre düzenleyici",
        GridStringId.MenuColumnColumnCustomization => "Kolon seçimi",
        GridStringId.MenuColumnBestFit => "En uygun genişlik",
        GridStringId.MenuColumnBestFitAllColumns => "Tüm kolonları sığdır",
        GridStringId.MenuColumnGroup => "Bu kolona göre grupla",
        GridStringId.MenuColumnRemoveColumn => "Kolonu gizle",
        GridStringId.MenuColumnClearFilter => "Filtreyi temizle",
        _ => base.GetLocalizedString(id),
    };
}
