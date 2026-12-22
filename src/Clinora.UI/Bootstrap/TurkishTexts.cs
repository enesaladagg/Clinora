namespace Clinora.UI.Bootstrap;

/// <summary>
/// Turkish for the English texts DevExpress shows by itself. Keyed by the English text, so one entry
/// serves the same words in tables, tabs, the text editor and file dialogs.
/// </summary>
internal static class TurkishTexts
{
    private static readonly Dictionary<string, string> Texts = new(StringComparer.Ordinal)
    {
        // General.
        ["OK"] = "Tamam", ["&OK"] = "&Tamam", ["Cancel"] = "Vazgeç", ["&Cancel"] = "&Vazgeç", ["&Apply"] = "&Uygula",
        ["Close"] = "Kapat", ["Error"] = "Hata", ["Warning"] = "Uyarı", ["Information"] = "Bilgi", ["Confirmation"] = "Onay",
        ["Invalid Value"] = "Geçersiz değer", ["Clear"] = "Temizle", ["Find"] = "Bul", ["Next"] = "Sonraki", ["Previous"] = "Önceki",
        ["None"] = "Yok", ["none"] = "yok", ["Name"] = "Ad", ["Type"] = "Tür", ["Size"] = "Boyut", ["Custom"] = "Özel",
        ["Web"] = "Web", ["System"] = "Sistem", ["Any"] = "Tümü", ["Enter text to search..."] = "Aramak için yazın…",
        ["No search results."] = "Aramayla eşleşen kayıt yok.", ["More items..."] = "Diğerleri…",
        ["Undo"] = "Geri al", ["Redo"] = "Yinele", ["Cut"] = "Kes", ["Copy"] = "Kopyala", ["Paste"] = "Yapıştır", ["Delete"] = "Sil",
        ["Select All"] = "Tümünü seç", ["First"] = "İlk", ["Last"] = "Son", ["Show Window List"] = "Açık ekranlar",

        // Tabs of the main window.
        ["Close All Documents"] = "Tümünü kapat", ["Close All But This"] = "Diğerlerini kapat", ["Close All But Pinned"] = "Sabitlenmeyenleri kapat",
        ["Float"] = "Ayrı pencereye al", ["Float All"] = "Tümünü ayrı pencereye al", ["Pin Tab"] = "Sekmeyi sabitle", ["Unpin Tab"] = "Sabitlemeyi kaldır",
        ["New Horizontal Tab Group"] = "Alta böl", ["New Vertical Tab Group"] = "Yana böl", ["New Tab Group"] = "Ekranı böl",
        ["Move to Next Tab Group"] = "Sonraki bölmeye taşı", ["Move to Previous Tab Group"] = "Önceki bölmeye taşı",
        ["Move to Main Document Group"] = "Ana bölmeye taşı", ["Windows..."] = "Pencereler…", ["Reset Window Layout"] = "Yerleşimi sıfırla",
        ["Workspaces..."] = "Çalışma alanları…", ["Dock"] = "Yerleştir", ["Dock All"] = "Tümünü yerleştir", ["Dock as Tabbed Document"] = "Sekme olarak yerleştir",
        ["Activate"] = "Göster", ["Maximize"] = "Büyüt", ["Restore"] = "Geri getir", ["Minimize"] = "Küçült",

        // Tables.
        ["Sort Ascending"] = "Artan sırala", ["Sort Descending"] = "Azalan sırala", ["Clear Sorting"] = "Sıralamayı temizle",
        ["Clear All Sorting"] = "Tüm sıralamayı temizle", ["Filter Mode"] = "Süzme biçimi", ["Value"] = "Değer", ["Display Text"] = "Görünen metin",
        ["Full Expand"] = "Tümünü aç", ["Full Collapse"] = "Tümünü kapat", ["Clear Grouping"] = "Gruplamayı temizle",
        ["Expand"] = "Aç", ["Collapse"] = "Kapat", ["Filter"] = "Süz", ["Sort"] = "Sırala", ["Customize"] = "Özelleştir", ["Column Chooser"] = "Kolon seçimi",
        ["Show Find Panel"] = "Arama alanını göster", ["Hide Find Panel"] = "Arama alanını gizle", ["Hide Auto Filter Row"] = "Kolon filtresini gizle",
        ["Show Auto Filter Row"] = "Kolon filtresini göster", ["Filter Editor..."] = "Filtre düzenleyici…", ["Filter Editor"] = "Filtre düzenleyici",
        ["Edit Filter"] = "Filtreyi düzenle", ["Conditional Formatting"] = "Koşullu biçimlendirme", ["Group Summary Editor..."] = "Grup özeti…",
        ["Expression Editor..."] = "İfade düzenleyici…", ["Sum"] = "Toplam", ["Min"] = "En küçük", ["Max"] = "En büyük", ["Count"] = "Adet", ["Average"] = "Ortalama",
        ["Update"] = "Güncelle", ["Columns"] = "Kolonlar", ["(Select All)"] = "(Tümünü seç)", ["Apply"] = "Uygula",
        ["Older;Last Month;Earlier this Month;Three Weeks Ago;Two Weeks Ago;Last Week;;;;;;;;Yesterday;Today;Tomorrow;;;;;;;;Next Week;Two Weeks Away;Three Weeks Away;Later this Month;Next Month;Beyond Next Month;"]
            = "Daha eski;Geçen ay;Bu ayın başı;Üç hafta önce;İki hafta önce;Geçen hafta;;;;;;;;Dün;Bugün;Yarın;;;;;;;;Gelecek hafta;İki hafta sonra;Üç hafta sonra;Bu ayın sonu;Gelecek ay;Daha sonra;",

        // Date filters.
        ["Show all"] = "Tümünü göster", ["Show Empty"] = "Boş olanlar", ["Filter by a specific date:"] = "Belirli bir tarih:",
        ["Beyond this year"] = "Bu yıldan sonra", ["Later this year"] = "Bu yıl içinde, daha sonra", ["Later this month"] = "Bu ay içinde, daha sonra",
        ["Next week"] = "Gelecek hafta", ["Later this week"] = "Bu hafta içinde, daha sonra", ["Tomorrow"] = "Yarın", ["Today"] = "Bugün", ["Yesterday"] = "Dün",
        ["Earlier this week"] = "Bu haftanın başı", ["Last week"] = "Geçen hafta", ["Earlier this month"] = "Bu ayın başı", ["Earlier this year"] = "Bu yılın başı",
        ["Prior to this year"] = "Bu yıldan önce", ["This week"] = "Bu hafta", ["This month"] = "Bu ay", ["This year"] = "Bu yıl", ["Earlier"] = "Daha önce", ["Beyond"] = "Daha sonra",
        ["Is this year"] = "Bu yıl", ["Is this month"] = "Bu ay", ["Is this week"] = "Bu hafta",

        // Filter editor.
        ["And"] = "Ve", ["Or"] = "Veya", ["Not And"] = "Ve değil", ["Not Or"] = "Veya değil", ["&And"] = "&Ve", ["O&r"] = "V&eya", ["and"] = "ve", ["from"] = "başlangıç", ["to"] = "bitiş",
        ["Is any of"] = "Şunlardan biri", ["Is none of"] = "Şunlardan hiçbiri", ["Begins with"] = "İle başlar", ["Ends with"] = "İle biter", ["Contains"] = "İçerir",
        ["Does not contain"] = "İçermez", ["Equals"] = "Eşittir", ["Does not equal"] = "Eşit değildir", ["Is between"] = "Arasında", ["Is not between"] = "Arasında değil",
        ["Is greater than"] = "Büyüktür", ["Is greater than or equal to"] = "Büyük veya eşittir", ["Is less than"] = "Küçüktür", ["Is less than or equal to"] = "Küçük veya eşittir",
        ["Is blank"] = "Boş", ["Is not blank"] = "Boş değil", ["Is null"] = "Boş", ["Is not null"] = "Boş değil", ["Is like"] = "Benzer", ["Is not like"] = "Benzemez",
        ["Add Condition"] = "Koşul ekle", ["Add Group"] = "Grup ekle", ["Clear All"] = "Tümünü temizle", ["Remove Group"] = "Grubu kaldır",
        ["Add Custom Expression"] = "Özel ifade ekle", ["Text"] = "Metin", ["Visual"] = "Görsel",
        ["(Enter a value)"] = "(Değer girin)", ["(Select an operator)"] = "(İşlem seçin)", ["Show rows where:"] = "Şu satırları göster:", ["Custom AutoFilter"] = "Özel filtre", ["Field"] = "Alan",

        // Text editor.
        ["Font..."] = "Yazı tipi…", ["Paragraph..."] = "Paragraf…", ["Tabs..."] = "Sekme durakları…", ["Bullets and Numbering..."] = "Madde işaretleri ve numaralar…",
        ["Bookmark..."] = "Yer işareti…", ["Hyperlink..."] = "Bağlantı…", ["New Comment"] = "Yeni açıklama", ["Increase Indent"] = "Girintiyi artır", ["Decrease Indent"] = "Girintiyi azalt",
        ["Font"] = "Yazı tipi", ["Font style"] = "Yazı stili", ["Font color"] = "Yazı rengi", ["Table"] = "Tablo", ["Insert"] = "Ekle", ["Paragraph"] = "Paragraf",

        // File dialogs.
        ["Open"] = "Aç", ["Save"] = "Kaydet", ["Save As"] = "Farklı kaydet", ["File Name:"] = "Dosya adı:", ["Make New Folder"] = "Yeni klasör", ["New Folder"] = "Yeni klasör",
        ["Folder:"] = "Klasör:", ["Date modified"] = "Değiştirme tarihi", ["Confirm Save As"] = "Farklı kaydetmeyi onayla", ["This folder is empty."] = "Bu klasör boş.",
        ["Working on it..."] = "Hazırlanıyor…", ["List"] = "Liste", ["Details"] = "Ayrıntılar", ["Tiles"] = "Döşemeler", ["Content"] = "İçerik",
        ["Large items"] = "Büyük", ["Medium items"] = "Orta", ["Small items"] = "Küçük", ["Extra large items"] = "Çok büyük",
        ["{0} already exists.\nDo you want to replace it?"] = "{0} zaten var.\nDeğiştirilsin mi?",
        ["The file name is not valid."] = "Dosya adı geçerli değil.",
        ["Path does not exist.\nCheck the path and try again."] = "Klasör bulunamadı.\nYolu kontrol edip yeniden deneyin.",
        ["File not found.\nCheck the file name and try again."] = "Dosya bulunamadı.\nAdı kontrol edip yeniden deneyin.",
    };

    /// <summary>The Turkish text, or the original when it is not one the user meets.</summary>
    public static string Of(string text)
        => text is not null && Texts.TryGetValue(text.Replace("\r\n", "\n"), out var turkish) ? turkish : text ?? string.Empty;
}
