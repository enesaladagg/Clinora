# Clinora Denetim Raporu (Faz 0)

**Tarih:** 22 Aralık 2026 · **İncelenen sürüm:** `777bf9b` · **Kod değişikliği:** yok

## 0. Yöntem ve sonuç

Kod tabanı üç ayrı salt okunur incelemeyle tarandı: mimari ve OOP, arayüz, altyapı ve güvenlik. YMH219 şablonu ayrıca satır satır okundu.

Bulguların yanındaki işaretler:

- **[D]**: ana denetimde kodda, ekran görüntüsünde veya komut çıktısında yeniden doğrulandı.
- **[İ]**: incelemede kod okunarak bulundu, ikinci kez doğrulanmadı.
- **[Ç]**: çıkarım; çalışan uygulamada sınanmalı.

**Başlangıç ölçümü [D]**

| Ölçüm | Sonuç |
|---|---|
| `dotnet build Clinora.slnx` | 0 hata, 1 uyarı (DevExpress değerlendirme bildirimi) |
| `dotnet test Clinora.slnx` | 91/91 |
| Standart WinForms kontrolü, düz `MessageBox.Show` | Bulunmadı |
| Ekran sayısı | 24 (3 kabuk, 10 modül, 11 diyalog) |

**Genel hüküm**

| Alan | Durum | Tek cümlelik gerekçe |
|---|---|---|
| Mimari ve OOP | Güçlü | Katmanlar temiz; State, kalıtım ve AI zinciri gerçek kodda kullanılıyor |
| Arayüz | Orta | Temiz ama ticari ürün hissi vermiyor; başlık, yazı tipi, durum gösterimi ve takvim zayıf |
| Altyapı ve güvenlik | İyi, açıkları var | Yetki servis katmanında; denetim günlüğü ve boşta kilit yok |
| YMH219 uyumu | **Yetersiz** | Çalışan yazılım uygun, rapor değil: zorunlu diyagramlar yok, başlık düzeni farklı |

### Önce ele alınması gereken on bulgu

| # | Bulgu | Faz |
|---|---|---|
| 1 | Zorunlu 5 UML diyagramı, Gantt ve ER diyagramı mevcut dönem raporunda yok | 2 |
| 2 | 24 ekrandan yaklaşık yarısı raporda gösterilmiyor; şablon her formun resmini istiyor | 4 |
| 3 | PDF çıktısı logosuz, tablosuz ve testsiz | 2 |
| 4 | Setup, Docker Desktop kurulu olmayan bilgisayarda uygulamayı açamıyor | 2 |
| 5 | İleri tarihli randevu "hasta geldi" kuralı, muayene açılarak atlanabiliyor | 3 |
| 6 | Yönetici, klinik düzenleme yetkisi olmadan alerji ve ilaç bilgisini değiştirebiliyor | 3 |
| 7 | Kaldırıcı, veritabanını silemese de parolaları siliyor; yeniden kurulum bağlanamaz | 2 |
| 8 | Canlı öneri her duraklamada yeni bir "onay bekleyen" rapor kaydediyor | 3 |
| 9 | Takvimde hekim adları ve randevu metinleri kesiliyor; "Takvim Rengi" ayarı takvimi etkilemiyor | 1 |
| 10 | Menüde etkin ekran belli değil; durumlar tüm hücreyi boyuyor | 1 |

---

## 1. Mimari ve OOP

### 1.1 Çözüm yapısı

```
Clinora.UI ──► Clinora.Business ──► Clinora.DataAccess ──► Clinora.Entities
     └───────────────────────────────────────────────────────────▲
```

| Proje | Görev | Elle yazılmış dosya |
|---|---|---|
| Entities | Varlıklar, durum sınıfları, enum'lar; dış bağımlılığı yok | 37 |
| DataAccess | EF Core, repository, Unit of Work, migration, örnek veri | 39 |
| Business | Servisler, doğrulama, yetki, AI zinciri, risk kuralları | 41 |
| UI | DevExpress ekranları, tema, PDF | 48 + 24 Designer |
| Tests | Birim ve PostgreSQL entegrasyon testleri | 10 |

- UI içinde `DbContext`, EF Core veya Npgsql yok; derleme düzeyinde de engelli. Business içinde EF Core yok. **[İ]**
- Repository arayüzleri DataAccess'te durduğu için yapı "Clean Architecture" değil, **N katmanlı mimari** olarak adlandırılmalı.

### 1.2 OOP ilkelerinin gerçek kullanımı

| İlke | Koddaki kanıt |
|---|---|
| Kapsülleme | `ClinicalRecord.Status` dışarıdan yazılamaz, yalnızca `Start/Suspend/Resume/Complete/Cancel` ile değişir. `Patient` koleksiyonları salt okunur |
| Kalıtım | `BaseEntity → Person → Patient / Doctor / ClinicStaff`; `ClinicalRecord → OutpatientConsultation / MultiSessionTherapyPlan` |
| Çok biçimlilik | `GetProgressPercentage`, `GetProcessSteps` ve `EnsureCanComplete` muayene ve tedavi planında farklı çalışır; servis türü sormadan çağırır |
| Soyutlama | `ITreatmentState`, `IClinicalAiProvider`, `IUnitOfWork`, `IRepository<T>`, `IDialogFactory` |

### 1.3 SOLID

| İlke | İyi örnek | Zayıf nokta |
|---|---|---|
| Tek sorumluluk | `RiskMerger`, `AppointmentConflictDetector` | `TreatmentForm` iki parçada 1.139 satır; `TreatmentService` 570 satır |
| Açık/kapalı | Yeni AI sağlayıcısı yeni sınıfla eklenir | Branş ayrımı bölüm koduna bağlı (`TreatmentService.SpecialtyOf`) |
| Liskov | Durum sınıfları birbirinin yerine geçer | Muayene askıya alınamaz; önceden `CanPerform` ile sorulabiliyor |
| Arayüz ayrımı | `ICurrentUser`, `ICreatesRecords` | `ITreatmentService` 18 metot |
| Bağımlılığın tersine çevrilmesi | Constructor injection, `TimeProvider` | `RiskRuleEngine` ve `EnsureOwner` statik |

### 1.4 Tasarım desenleri

State, Strategy (AI sağlayıcıları), sıralı yedekleme zinciri, basit devre kesici (`ProviderHealthTracker`), Template Method, Repository, Unit of Work, Factory, Interceptor, Dependency Injection ve DTO kullanılıyor. `AiFallbackChain` klasik "Chain of Responsibility" değildir; raporda "zincir benzeri yedekleme" denmeli.

### 1.5 Mantık hataları ve temizlik

| Önem | Bulgu | Yer |
|---|---|---|
| Yüksek | İleri tarihli randevuya muayene açılınca hasta "geldi" sayılıyor; tarih kuralı yalnızca `CheckInAsync` içinde **[D]** | `TreatmentService.OpenConsultationAsync` |
| Orta | Kullanıcı mesajına İngilizce durum adı giriyor ("Randevu durumu Completed iken…") **[D]** | `Appointment.TransitionTo` |
| Orta | Critical risk seansta kesin ret, reçetede gerekçeyle geçilebiliyor; bilinçliyse belgelenmeli **[D]** | `TreatmentService`, `PrescriptionService` |
| Orta | Özet, açık kayıtları "Devam ediyor" metniyle buluyor; başlık değişirse sessizce bozulur **[D]** | `SummaryComposer` |
| Düşük | Her hekim başka hekimin randevusunu değiştirebiliyor; klinik kayıtlarda bu denetim var **[İ]** | `AppointmentService` |
| Düşük | Çağrılmayan kod: `ExecuteInTransactionAsync`, `AiAnalysisReport.IsSample`, `MurmurDescription` **[İ]** | – |
| Düşük | Parola kuralı, telefon kalıbı ve rol adları birden çok yerde yazılı **[İ]** | – |

---

## 2. Arayüz ve tasarım denetimi

### 2.1 Ekran envanteri

Y = Yönetici, H = Hekim, K = Hasta Kabul

| # | Ekran | Sınıf | Kim açar | Tasarım önceliği |
|---|---|---|---|---|
| 1 | Açılış | `SplashForm` | Herkes | Yüksek |
| 2 | Giriş | `LoginForm` | Herkes | Yüksek |
| 3 | Ana pencere | `MainForm` | Herkes | Yüksek |
| 4 | Özet Paneli | `DashboardModule` | Y, H | Yüksek |
| 5 | Bugün | `TodayListControl` | Y, H, K | Yüksek |
| 6 | Hastalar | `PatientListControl` | Y, H, K | Orta |
| 7 | Randevu Takvimi | `SchedulerModule` | Y, H, K | Yüksek |
| 8 | Muayene ve Tedavi | `TreatmentListControl` | Y, H | Orta |
| 9 | AI Rapor Geçmişi | `AiReportListControl` | Y, H | Orta |
| 10 | Hekimler | `DoctorListControl` | Y | Orta |
| 11 | Bölümler | `DepartmentListControl` | Y | Orta |
| 12 | Personel | `StaffListControl` | Y | Orta |
| 13 | Ayarlar | `SettingsModule` | Y, H, K | Orta |
| 14 | Hasta kartı | `PatientEditForm` | Y, H, K | Yüksek |
| 15 | Randevu | `AppointmentEditForm` | Y, H, K | Orta |
| 16 | Muayene / tedavi kaydı ve AI paneli | `TreatmentForm` | H; Y salt okunur | Yüksek |
| 17 | Reçete | `PrescriptionForm` | H | Orta |
| 18 | Seans planlama | `SessionForm` | H | Orta |
| 19 | Seans sonucu | `SessionResultForm` | H | Orta |
| 20 | Yeni tedavi planı | `TherapyPlanForm` | H | Orta |
| 21 | Hekim kartı | `DoctorEditForm` | Y | Orta |
| 22 | Personel kartı | `StaffEditForm` | Y | Orta |
| 23 | Bölüm kartı | `DepartmentEditForm` | Y | Orta |
| 24 | Giriş hesabı | `AccountForm` | Y | Orta |

18, 19 ve 20 numaralı ekranlar yalnızca koddan değerlendirildi; güncel görüntüleri yok.

### 2.2 Bütün uygulamayı etkileyen kusurlar

| Önem | Bulgu | Kaynak |
|---|---|---|
| Yüksek | Mavi başlık, araç çubuğu, sekmeler ve durum çubuğu üst üste; sayfa başlığı yok **[D]** | `MainForm` |
| Yüksek | Menüde etkin öğe işareti yok **[D]** | `MainForm.BuildNavigation` |
| Yüksek | Durum tüm hücreyi boyuyor; "Tamamlandı" sütunu gri bir duvar oluyor **[D]** | `GridHelpers` |
| Yüksek | Gövde ve başlık yazı tipleri farklı; varsayılan yazı tipi ayarlanmamış **[D]** | `UiSetup` |
| Yüksek | Doğrulama hatası hem alanda hem açılır kutuda çıkıyor **[D]** | `BaseEditForm.Save` |
| Orta | İki farklı ana mavi kullanılıyor (tema ve düğme) **[İ]** | `Theme` |
| Orta | Araç çubuğu metinleri düğmelerle aynı hizada değil; gizlenen düğme boşluk bırakıyor **[D]** | "Bugün", "Hastalar" |
| Orta | Kaydetme ve silme sonrası bildirim yok; bazı bilgiler modal kutuyla veriliyor **[İ]** | – |
| Orta | Klavye kısayolu ve erişilebilirlik adı yok **[İ]** | – |
| Orta | Renk ve yazı tipleri temadan bağımsız olarak birçok formda sabit yazılmış **[İ]** | `DashboardModule`, `TreatmentForm`, `LoginForm` |

### 2.3 Ekran bazında öne çıkanlar

| Ekran | Kusurlar |
|---|---|
| Açılış | Standart çerçeveli küçük kutu; tek sabit metin, gerçek adım yok; hata metni kullanıcıya Docker komutu söylüyor |
| Giriş | Küçük, sabit boyutlu diyalog; "Çıkış" birincil düğmeyle eşit genişlikte. İyi yönleri: satır içi hata, Caps Lock uyarısı, parola göster |
| Özet Paneli | Hekimde üçüncü gösterge çerçeveden taşıyor **[D]**; hazır aralık düğmeleri hizasız **[D]**; "%7" ve "40%" yazımı farklı **[D]**; "Devam ediyor" tabloda sarı, grafikte mavi |
| Bugün | Dakikada bir yenilenirken bekleme paneli listenin üstünde beliriyor **[Ç]**; arama ve durum filtresi yok; sayaçlar düz metin |
| Hastalar | İki arama kutusu üst üste **[D]**; T.C. kimlik no listede maskesiz |
| Takvim | Pastel hekim renkleri zemini boyuyor; başlıklar "Uzm. Dr…" diye kesiliyor; dar randevular "K Ö (" görünüyor; işlemler yalnızca sağ tıkta **[D]** |
| Muayene | İçerikten önce uzun bir üst alan; AI için dört ayrı ad ve giriş noktası; Copilot sonucu düz metin; "İptal Et" vazgeç gibi okunuyor |
| Reçete | Kritik uyarı ikonsuz, düz metin blok; pencerede hasta adı yok **[D]** |
| Hasta kartı | Alanlar gruplanmamış; zorunlu alan işareti ve T.C./telefon maskesi yok; yeni kayıtta doğum tarihi ve cinsiyet dolu geliyor, yanlış veri riski **[D]** |
| Tanım listeleri | "ABC" filtre satırı eski görünüyor; hesap durumu onay kutusu olarak duruyor |
| AI Rapor Geçmişi | Açılışta boş; milisaniye ve teknik yedekleme izi kullanıcıya gösteriliyor |

### 2.4 Yerelleştirme

- Yalnızca temel düzenleyici ve tablo metinleri çevrilmiş. Takvim, metin düzenleyici (epikriz), sekme, grafik ve yazdırma bileşenlerinin çevirisi yok. **[D]**
- Olağan akışta görülebilecek İngilizce yerler: bölüm kartındaki renk seçici ve tarih sütunu filtresi. **[İ]**
- "Hekim/Doktor" ve "zeka/zekâ" karışık kullanılıyor.

### 2.5 İstenen tasarım hedeflerine uzaklık

| Hedef | Durum |
|---|---|
| Bölünmüş giriş ekranı ve sistem durumu | Eksik |
| Gerçek adımlı açılış, "Yeniden Dene" | Kısmi (yeniden deneme var) |
| Sayfa başlığı, avatar, rol etiketi | Kısmi (yalnızca kullanıcı menüsü) |
| Daraltılabilir menü, etkin işaret, sabit profil | Eksik |
| Durum rozetleri (pill) | Eksik |
| Tablo satır yüksekliği 36-42 | Kısmi (30) |
| İkonlu boş durum | Kısmi (yalnızca metin) |
| Arama, filtre, PDF/Excel dışa aktarma | Kısmi; dışa aktarma hiç yok **[D]** |
| Diyalog başlığı ve sağa yaslı düğmeler | Kısmi (başlık bandı yok) |
| Kayan bildirimler | Kısmi (iki risk uyarısı) |

---

## 3. YMH219 uyum matrisi

"Mevcut rapor", yerelde duran dönem raporudur (11 Aralık, 20 sayfa).

| Madde | Durum | Açıklama |
|---|---|---|
| Kapak | İyileştirilmeli | Şablondaki kapak düzeni ve proje yürütücüleri esas alınmalı |
| Önsöz ve Teşekkür | **Eksik** | Kaynak bildirme taahhüdüyle birlikte öğrencinin kendisi yazmalı |
| 1.1 Tanıtım · 1.2 Amaç | İyileştirilmeli | İçerik var, başlıklar şablonla aynı değil |
| 1.3 Kapsam | İyileştirilmeli | Ayrı bölüm olarak yazılmalı |
| 1.4 Teknolojiler | Mevcut | Sürümler güncellenmeli |
| 2.1 Sistemin kullanıcıları | İyileştirilmeli | Üç rol ve yetki tablosu koddan üretilebilir |
| 2.2 Gantt iş akış diyagramı | **Eksik** | Commit tarihlerinden üretilecek (7-22 Aralık) |
| 2.3 İşlevsel ihtiyaçlar | **Eksik** | Numaralı gereksinim listesi yok |
| 2.4 İşlevsel olmayan ihtiyaçlar | **Eksik** | Güvenlik, performans, kullanılabilirlik |
| 2.5 Class diyagramı | **Eksik** | Raporda yalnızca katman şekli var |
| 2.5 Activity diyagramı | **Eksik** | Randevudan tedaviye akış |
| 2.5 Use-Case diyagramı | **Eksik** | 3 rol + AI servisleri |
| 2.5 Sequence diyagramı | **Eksik** | AI risk analizi ve reçete |
| 2.5 Interaction diyagramı | **Eksik** | Numaralı iletişim diyagramı |
| 3.1 Tüm formların resimli açıklaması | **Eksik** | Raporda 13 ekran görüntüsü var; tanım listeleri, kartlar, açılış ve seans formları yok |
| 3.2 ER diyagramı | **Eksik** | 16 tablo; ilk tasarım belgesindeki ERD güncel değil |
| 3.3 `.pdf` çıktısı | İyileştirilmeli | Reçete ve epikriz PDF'i çalışıyor; logo, tablo ve test yok |
| 4.1 Eksik kalan modüller | İyileştirilmeli | "Sınırlar" bölümü şablona göre ayrılmalı |
| 4.2 Zenginleştirecek modüller | İyileştirilmeli | Aynı |
| 5 Setup (.exe) | İyileştirilmeli | Paket üretiliyor; Docker gereksinimi ve kaldırıcı hatası giderilmeli |
| 5 Resimli kurulum anlatımı | **Eksik** | Sihirbaz görüntüleri alınmalı |
| 6 Sonuç | İyileştirilmeli | Artı, eksi, tercih sebebi ve kişisel katkı ayrı yazılmalı |
| 7 Kaynaklar | İyileştirilmeli | Belge adları var; bağlantılar ve kullanılan tüm kaynaklar eklenmeli |

Önsöz ve "projenin size katkısı" bölümleri kişisel ifadelerdir. Taslakta yer tutucu bırakılacak, metni öğrenci yazacak.

---

## 4. Altyapı ve güvenlik

### 4.1 İyi durumda olanlar

- Güncel dosyalarda parola, bağlantı dizesi veya API anahtarı yok; yerel ayar dosyaları Git dışında.
- Yetki denetimi servis katmanında; arayüz atlansa da geçerli. **[İ]**
- Çakışan randevu veritabanı kısıtıyla da engelleniyor; eşzamanlı değişiklik denetimi var. **[İ]**
- `.Result` / `.Wait()` derleme hatası; işlemler asenkron ve iptal edilebilir. **[İ]**
- Örnek veri tekrar çalıştırılabilir ve testli. **[İ]**

### 4.2 Bulgular

| Önem | Bulgu | Yer |
|---|---|---|
| Yüksek | Kaldırıcı, veritabanı silinemese de yerel parolaları siliyor **[D]** | `kurulum-paketi/Clinora.iss` |
| Yüksek | Yönetici tıbbi profili değiştirebiliyor; koruma `EditClinical` yerine `ViewClinical` izninde **[D]** | `PatientServices.SaveAsync` |
| Yüksek | Denetim günlüğü yok: kim hangi kaydı gördü, giriş denemeleri, eski/yeni değer tutulmuyor **[İ]** | – |
| Yüksek | AI maskesi bazı yazımları kaçırabiliyor (kesmesiz ekli ad, boşluklu T.C. no, sabit hat); Ayarlar metni kesin konuşuyor **[İ]** | `PatientDataMinimizer` |
| Yüksek | Uzak AI'a özet ve canlı öneri kendiliğinden gidiyor; kapatma ayarı yok **[D]** | `TreatmentForm.Copilot` |
| Orta | Canlı öneriler onay bekleyen rapor olarak birikiyor **[D]** | `AiAnalysisService.StoreAsync` |
| Orta | Bütün açılış hataları "veritabanına bağlanılamadı" oluyor; kurulu sürümde pakette olmayan dosyalar öneriliyor **[İ]** | `SplashForm`, `Program` |
| Orta | Genel hata yakalayıcılar geç bağlanıyor; bozuk ayar dosyası çökertebilir **[D]** | `Program.Main` |
| Orta | Parola özeti 210.000 yineleme; OWASP PBKDF2-SHA256 için 600.000 öneriyor **[D]** | `PasswordHasher` |
| Orta | Hesap kilidi mesajı kullanıcı adının varlığını belli ediyor; boşta kilit yok **[İ]** | `AuthenticationService` |
| Orta | AI raporları ve tedavi listesi bütünüyle belleğe alınıyor **[İ]** | `AiReportService`, `TreatmentService` |
| Orta | Git geçmişinin ilk commit'inde eski varsayılan parolalar var; hiçbir ortamda kullanılmamalı **[D]** | Git geçmişi |
| Düşük | Log dosyalarında saklama süresi ve boyut sınırı yok **[İ]** | `FileLoggerProvider` |
| Düşük | PDF üretimi arayüz iş parçacığında, bekleme göstergesi yok **[İ]** | `ClinicalDocuments` |
| Düşük | README kurulum paketinden söz etmiyor; ayar örneği (`appsettings.example.json`) yok **[İ]** | – |

### 4.3 Testler

91 test AI zincirini, servis akışlarını, durum geçişlerini ve veritabanı kısıtlarını kapsıyor. Eksikler: rol × izin tablosu, doğrulama kuralları, PDF ve arayüz. "159 ekran kontrolü" depoda olmayan geçici programlarla yapıldı; Faz 4'teki yakalama modu bunu tekrarlanabilir hale getirecek.

---

## 5. Uygulama planı

| Faz | İçerik | Ana risk |
|---|---|---|
| 1 | `ClinoraTheme`, rozetler, bildirimler, kabuk, açılış, giriş, özet, takvim, tablolar, diyaloglar, yerelleştirme | Designer satır yükseklikleri; stil bazı yerlerde kontrol adına bağlı |
| 2 | XtraReport ile PDF, 7 diyagram, setup düzeltmeleri, kurulum rehberi | DevExpress değerlendirme sürümü PDF'e kendi yazısını basar |
| 3 | Bölüm 1.5 ve 4.2'deki düzeltmeler, testler, QA listesi | Denetim günlüğü migration gerektirir |
| 4 | Yakalama modu, tasarım denetimi, rapor taslağı, README | Görüntüler yalnızca kurgusal veriyle alınmalı |

Var olan `kurulum-paketi/` klasörü `installer/` altına, `docs/ekranlar/` ise `docs/screenshots/` altına taşınacak; ikinci bir kopya oluşturulmayacak.

## 6. Karar bekleyen konular

1. **Ana pencere türü.** Proje kuralı `RibbonForm`, yeni istek `FluentDesignForm` diyor. **Öneri:** `RibbonForm` korunur, şerit görünmez hale getirilir; başlık alanı ve daraltılabilir menü `AccordionControl` ile kurulur. Hedeflenen görünüm, sekme ve odak davranışını bozmadan elde edilir.
2. **Setup ve Docker.** Şu anki setup, değerlendirecek kişinin bilgisayarında Docker Desktop ister. **Öneri:** taşınabilir PostgreSQL pakete eklenir, Docker yalnızca geliştirme için kalır. Paket büyür ama kurulum tek başına çalışır.
3. **DevExpress lisansı.** Değerlendirme sürümü dağıtıma izin vermiyor ve süresi sınırlı; ders ise setup teslimi istiyor. Sunum tarihinde sürenin dolup dolmadığı ve teslim için uygun lisans öğrenci tarafından netleştirilmeli.
4. **Ödeme modülü.** Projede ödeme veya fatura yok. **Öneri:** eklenmesin, raporun 4.2 bölümünde geliştirme fikri olarak yazılsın.
5. **AI'ın kendiliğinden çalışması.** **Öneri:** Ayarlar'a açma/kapama seçeneği eklensin.
