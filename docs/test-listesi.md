# Test Listesi

**Sürüm:** 1.6 · **Tarih:** 28 Aralık 2026

Bu liste iki bölümdür: otomatik testlerin neyi kapsadığı ve teslimden önce elle denenecek adımlar.
Elle bölümdeki kutular boştur; denedikçe işaretleyin.

## 1. Otomatik testler

```powershell
dotnet test Clinora.slnx
```

Docker'da PostgreSQL çalışıyor olmalıdır. Testler geçici bir veritabanı açar ve sonunda siler; `clinora` veritabanına dokunmaz.

| Konu | Test sınıfı | Sınanan |
|---|---|---|
| Yetki | `AccessTests` | 13 yetki × 3 rol tablosunun tamamı; yönetici ve hasta kabulün klinik servislerde reddi |
| Giriş güvenliği | `AccessTests`, `ClinicalFlowTests` | Aynı ret yanıtı, 5 denemede kilit, eski parola özetinin yenilenmesi, boşta kilidin parolayla açılması |
| İşlem geçmişi | `AccessTests` | Kim, hangi alan; tıbbi değerin yazılmaması; yalnızca yöneticinin okuması |
| Doğrulama | `ValidationTests` | Hasta, randevu, klinik veri, reçete ve tedavi planı kuralları |
| Maskeleme | `MaskingTests` | Ad (ekli ve Türkçe harfsiz), T.C. no, cep ve sabit telefon, e-posta; klinik değerlerin bozulmaması |
| Yapay zekâ zinciri | `AiPipelineTests` | Yedeğe geçiş, zaman aşımı, bozuk yanıt, devre kesici |
| Klinik akış | `ServiceTests`, `ClinicalFlowTests` | Randevudan reçeteye, seanslar, çakışma, ileri tarihli randevu kuralı |
| Laboratuvar | `LaboratoryTests`, `LaboratoryFlowTests` | Referans sınırları, cinsiyete göre aralık, parça parça gelen sonuç, muayene bittikten sonra giriş, yetki, eşzamanlı değişiklik |
| Görüntüleme | `ImagingTests`, `ImagingFlowTests` | Kalp pili ve gebelik uyarısında zorunlu gerekçe, sağ-sol seçimi, görüntü türü, boyutu ve sayısı, rapor düzeltme, yetki, eşzamanlı değişiklik |
| Alan kuralları | `DomainRulesTests`, `TreatmentLifecycleTests`, `RulesTests` | Durum geçişleri, risk kuralları, T.C. no |
| Özet paneli | `DashboardTests` | Oranlar, hekime göre daralma |
| Veritabanı | `PersistenceTests`, `SeedCalendarTests` | Kısıtlar, silme, sürüm denetimi; örnek verinin farklı tarihlerde kurulması ve ikinci açılışta değişmemesi |
| PDF | `DocumentTests` | Reçete, epikriz, tetkik sonucu ve görüntüleme raporunun gerçek PDF olması, içeriği, eksik sonucun belirtilmesi, uzun reçetenin sayfalara bölünmesi |
| Pencere katmanı | `ShellTests` | Boşta süre, hata metni, günlük temizliği, tercihler, Türkçe karşılıklar |
| Ekran görüntüsü modu | `ScreenshotTests` | Normal açılışta devreye girmemesi; yalnızca örnek veritabanını kabul etmesi |

## 2. Elle denetim

### 2.1 Açılış ve giriş

- [ ] Docker kapalıyken açılış ekranı sorunu Türkçe anlatır ve **Tekrar Dene** çalışır.
- [ ] Yanlış parola ile yanlış kullanıcı adı aynı iletiyi verir.
- [ ] Caps Lock uyarısı ve parolayı göster düğmesi çalışır.
- [ ] 10 dakika dokunulmayan oturum kilitlenir; pencereler gizlenir, parola girilince yazılmakta olan metin yerindedir.
- [ ] Kilit ekranında parolayı göster düğmesi çalışır; Caps Lock açıkken uyarı çıkar.
- [ ] Kilit ekranındaki **Oturumu Kapat** onay ister; kaydedilmemiş muayene açıkken de giriş ekranına döner.

### 2.2 Hasta Kabul (`kabul`)

- [ ] **Bugün** listesiyle açılır; menüde klinik ve yönetim ekranları yoktur.
- [ ] Cinsiyet seçilmeden hasta, hekim veya personel kaydedilmez.
- [ ] Zorunlu alan boşken kayıt yapılmaz; alan işaretlenir ve pencerede açıklanır.
- [ ] Geçersiz T.C. kimlik numarası reddedilir.
- [ ] Hasta kartında alerji ve ilaç sekmeleri görünmez.
- [ ] Aynı saate ikinci randevu reddedilir.
- [ ] İleri tarihli randevuda **Hasta Geldi** kapalıdır.
- [ ] Bugün listesi ilk açık randevuya gelir; **Gelmedi** düğmesi randevuyu işaretler.
- [ ] Boş saate tıklanınca randevunun saati değişir.
- [ ] Takvimde randevu sürüklenip bırakılınca yeni saat kaydedilir.

### 2.3 Hekim (`dr.aydin`, `dr.arslan`)

- [ ] Ayşe Yılmaz'ın muayenesinde penisilin alerjisi üstte görünür.
- [ ] Amoksisilin seçilince kritik uyarı çıkar; gerekçesiz reçete yazılmaz.
- [ ] Ali Çelik'e `TENS` seansı reddedilir; seans sayısı artırılınca `Egzersiz tedavisi` planlanır.
- [ ] Günü gelmemiş seansta **Tamamlandı**, saati gelmemiş seansta **Gelmedi** düğmesi kapalıdır.
- [ ] Hekimde **Yeni Hasta** ve **Sil** düğmeleri yoktur; var olan hastanın kartı düzenlenir.
- [ ] İleri tarihli randevuda **Muayeneyi aç** kapalıdır.
- [ ] Not yazarken canlı öneri gelir; açılmadıkça AI Rapor Geçmişi'nde görünmez.
- [ ] **Ayarlar**'da otomatik öneri kapatılınca yazarken istek gitmez; düğmeyle istenen analiz çalışır.
- [ ] İnternet yokken yanıt çevrimdışı motordan gelir ve bu ekranda yazar.
- [ ] **Laboratuvar** sekmesinde tetkik istenir, sonuç girilir; sınır dışı değer kırmızıdır ve grafik seçili tetkike göre değişir.
- [ ] Tamamlanmış muayenede yeni tetkik istenemez, bekleyen sonuç girilebilir.
- [ ] Menüde **Laboratuvar** hekimin kendi tetkiklerini, **Görüntüleme** kendi görüntüleme istemlerini listeler; **Sonuç bekleyenler** ve **Rapor bekleyenler** gelmeyenleri bırakır.
- [ ] **Görüntüleme** sekmesinde Ali Çelik için MR istenirken kalp pili uyarısı çıkar; gerekçe yazılmadan kaydedilmez.
- [ ] Doğurganlık çağındaki kadın hastada röntgen ve tomografi gebelik olasılığını sorar; ultrason ve MR sormaz.
- [ ] Görüntüleme raporuna JPG ve PNG eklenir, büyütülür ve çıkarılır; 10 MB üstü ya da bozuk dosya adıyla birlikte reddedilir.
- [ ] Görüntüleme PDF'i klinik bilgi, teknik, bulgular ve sonuç sırasındadır; çekim görüntüleri son sayfadadır.
- [ ] Reçete ve epikriz PDF'i açılır; Türkçe harfler ve tablo doğrudur.
- [ ] Laboratuvar sekmesinde **PDF Kaydet** seçili istemin bütün sonuçlarını yazar; bekleyen sonuç varsa başlık "Tetkik Ön Raporu" olur, hiç sonuç yoksa düğme kapalıdır.
- [ ] Tamamlanmamış kaydın epikriz PDF'i "Epikriz Taslağı" başlığı ve TASLAK damgası taşır.
- [ ] Tedavi planında **Seanslar** sekmesi sıradaki seans seçili açılır.
- [ ] Tamamlanan kayıt değiştirilemez.
- [ ] Kaydedilmemiş değişiklikle pencere kapatılırken soru sorulur.

### 2.4 Yönetici (`admin`)

- [ ] Menüde **Muayene ve Tedavi**, **Laboratuvar**, **Görüntüleme** ve **AI Rapor Geçmişi** yoktur.
- [ ] Yeni hekim, çalışma saati ve giriş hesabı eklenir; yeni hesapla giriş yapılır.
- [ ] Giriş hesabı, parola boş bırakılarak düzenlenir ve eski parola çalışmaya devam eder.
- [ ] Geçmişi olan hekim silinemez ve neden söylenir.
- [ ] **İşlem Geçmişi** az önceki değişikliği ve kime ait olduğunu gösterir; tarih aralığı ve arama çalışır.
- [ ] Listeler PDF ve Excel olarak kaydedilir.

### 2.5 Görünüm

- [ ] Ekranlar %100, %125 ve %150 ölçekte kesilmeden görünür.
- [ ] 1440×900 pencerede yatay kaydırma çıkmaz.
- [ ] Sekme tuşu sırası mantıklıdır; Esc pencereyi kapatır, Enter ana düğmeyi çalıştırır.
- [ ] **F5** açık ekranı yeniler, **Ctrl+N** Hastalar ekranında yeni hasta, takvimde yeni randevu açar; hekim hesabında açmaz.
- [ ] Zorunlu alanların adında yıldız (*) vardır.
- [ ] İngilizce kalmış metin yoktur.

### 2.6 Hata durumları

- [ ] Uygulama açıkken veritabanı durdurulur: ileti veritabanını söyler, uygulama kapanmaz, yeniden başlatınca çalışır.
- [ ] Beklenmeyen hatanın kodu `%LOCALAPPDATA%\Clinora\logs` altındaki dosyada bulunur.
- [ ] İki pencerede aynı hasta değiştirilir: ikinci kayıt reddedilir ve güncel verinin yüklenmesi istenir.

## 3. Bilinen sınırlar

- Risk kuralları örnek düzeydedir, bir hekim tarafından doğrulanmamıştır.
- Tetkik listesi ve erişkin referans aralıkları örnektir; sonuçlar elle girilir, laboratuvar cihazına bağlantı yoktur.
- Görüntüleme raporu ve görüntüleri elle eklenir; cihaz, DICOM/PACS ve e-Nabız bağlantısı yoktur, yapay zekâ görüntü yorumlamaz.
- Örnek çekim görüntüleri çizimdir ve bu üzerlerinde yazar; gerçek hasta görüntüsü değildir.
- Örnek tetkik ve görüntüleme sonuçları yalnızca yeni kurulan veritabanında bulunur; eski veritabanına tablolar boş eklenir.
- Notta geçen üçüncü kişilerin adları güvenle maskelenemez; yapay zekâya yalnızca kurgusal veri gönderilmelidir.
- Reçete çıktısı örnektir, resmî e-reçete değildir. DevExpress değerlendirme sürümü PDF'lere kırmızı bir bildirim ekler.
- DevExpress değerlendirme süresi sınırlıdır ve uygulama dağıtılamaz.
- Takvimde sürükleyip bırakma ve sağ tık menüsü yalnızca elle denenir.
- Diş ve eklem hareket açıklığı bulguları ekranda düzenlenemez; kayıttaki veri korunur.
- Boşta kilit yalnızca bu uygulamadaki klavye ve fare kullanımına bakar.
- İşlem geçmişini, veritabanına doğrudan erişebilen biri değiştirebilir.
- Özet paneli bütün tedavi planlarını belleğe alır; çok büyük veride yavaşlar.
