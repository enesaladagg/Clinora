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
        StringId.TextEditMenuUndo => "&Geri al",
        StringId.TextEditMenuCut => "&Kes",
        StringId.TextEditMenuCopy => "K&opyala",
        StringId.TextEditMenuPaste => "&Yapıştır",
        StringId.TextEditMenuDelete => "&Sil",
        StringId.TextEditMenuSelectAll => "&Tümünü seç",
        StringId.CheckChecked => "Seçili",
        StringId.CheckUnchecked => "Seçili değil",
        StringId.CheckIndeterminate => "Belirsiz",
        _ => TurkishTexts.Of(base.GetLocalizedString(id)),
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
        GridStringId.FindControlFindButton => "Bul",
        GridStringId.FindControlClearButton => "Temizle",
        GridStringId.FindControlNextButton => "Sonraki",
        GridStringId.FindControlPrevButton => "Önceki",
        GridStringId.FindNullPrompt => "Aramak için yazın...",
        GridStringId.FilterPanelCustomizeButton => "Filtreyi düzenle",
        GridStringId.PopupFilterAll => "(Tümü)",
        GridStringId.PopupFilterCustom => "(Özel)",
        GridStringId.PopupFilterBlanks => "(Boş olanlar)",
        GridStringId.PopupFilterNonBlanks => "(Dolu olanlar)",
        GridStringId.MenuColumnShowColumn => "Bu kolonu göster",
        GridStringId.MenuColumnUnGroup => "Gruplamayı kaldır",
        GridStringId.MenuColumnShowAutoFilter => "Kolon filtresini göster",
        GridStringId.MenuGroupPanelShow => "Gruplama alanını göster",
        GridStringId.MenuGroupPanelHide => "Gruplama alanını gizle",
        GridStringId.MenuColumnGroupBox => "Gruplama alanı",
        GridStringId.MenuGroupRowExpand => "Aç",
        GridStringId.MenuGroupRowCollapse => "Kapat",
        GridStringId.GridGroupPanelText => "Gruplamak için bir kolon başlığını buraya sürükleyin",
        GridStringId.GridNewRowText => "Yeni kayıt eklemek için buraya tıklayın",
        GridStringId.ColumnViewExceptionMessage => "Değeri düzeltmek ister misiniz?",
        GridStringId.CustomizationCaption => "Kolon seçimi",
        GridStringId.CustomizationColumns => "Kolonlar",
        _ => TurkishTexts.Of(base.GetLocalizedString(id)),
    };
}

internal sealed class TurkishBarLocalizer : DevExpress.XtraBars.Localization.BarLocalizer
{
    public override string GetLocalizedString(DevExpress.XtraBars.Localization.BarString id)
        => TurkishTexts.Of(base.GetLocalizedString(id));
}

internal sealed class TurkishDocumentLocalizer : DevExpress.XtraBars.Docking2010.DocumentManagerLocalizer
{
    public override string GetLocalizedString(DevExpress.XtraBars.Docking2010.DocumentManagerStringId id)
        => TurkishTexts.Of(base.GetLocalizedString(id));
}

internal sealed class TurkishSchedulerLocalizer : DevExpress.XtraScheduler.Localization.SchedulerLocalizer
{
    public override string GetLocalizedString(DevExpress.XtraScheduler.Localization.SchedulerStringId id)
        => TurkishTexts.Of(base.GetLocalizedString(id));
}

internal sealed class TurkishRichEditLocalizer : DevExpress.XtraRichEdit.Localization.XtraRichEditLocalizer
{
    public override string GetLocalizedString(DevExpress.XtraRichEdit.Localization.XtraRichEditStringId id)
        => TurkishTexts.Of(base.GetLocalizedString(id));
}

internal sealed class TurkishFileDialogLocalizer : DevExpress.Dialogs.Core.Localization.DialogsLocalizer
{
    public override string GetLocalizedString(DevExpress.Dialogs.Core.Localization.DialogsStringId id)
        => TurkishTexts.Of(base.GetLocalizedString(id));
}
