<!--
Rapor taslağı: YMH219 proje rapor şablonunun başlıklarını izler.
[DOLDURUN: ...] işaretli yerler öğrencinin kendi cümleleriyle yazılmalıdır.
Öğrenci numarası herkese açık depoya yazılmaz; yalnızca teslim edilen belgeye eklenir.
-->

<div align="center">

**FIRAT ÜNİVERSİTESİ**
**TEKNOLOJİ FAKÜLTESİ**
**Yazılım Mühendisliği Bölümü**

YMH219 - NESNE TABANLI PROGRAMLAMA
Dersi Proje Uygulaması ve Dokümantasyonu

# Clinora
Klinik Yönetimi, Tedavi Süreci Takibi ve Yapay Zekâ Destek Otomasyonu

**Geliştiren**
[DOLDURUN: öğrenci numarası] Enes ALADAĞ

**Proje Yürütücüleri**
Dr. Öğr. Üyesi V. Cem BAYDOĞAN
Arş. Gör. Beyzanur DURMUŞ

ARALIK - 2026

</div>

---

# ÖNSÖZ VE TEŞEKKÜR

[DOLDURUN: kendi teşekkür cümleleriniz]

Bu projeyi gerçekleştirme aşamasında yararlandığım her kaynağı kaynaklar kısmında bildirdiğimi taahhüt ederim.

Enes ALADAĞ

---

# 1. GİRİŞ

## 1.1. Projenin Tanıtılması

Clinora, bir polikliniğin günlük işlerini tek programda toplayan bir Windows masaüstü uygulamasıdır. Hasta kaydı,
randevu, muayene, birden çok seansa yayılan tedavi, reçete ve epikriz aynı kayıt üzerinde ilerler. Hekim not yazarken
yapay zekâ öneri hazırlar; ilaç ve işlem riskleri ise yapay zekâdan bağımsız, sabit kurallarla denetlenir.

Uygulamadaki bütün kişi verileri kurgusaldır.

## 1.2. Projenin Amacı

- Tek muayene ile çok seanslı tedaviyi aynı sistemde izlemek.
- Aynı hekime veya hastaya çakışan randevu verilmesini engellemek.
- Alerjisi veya kalp pili olan hastada riskli ilaç ve işlemi seçim anında göstermek.
- Yapay zekâyı karar veren değil, hekimin onayladığı bir yardımcı olarak kullanmak.
- Nesne tabanlı programlama ilkelerini gerçek bir problemde uygulamak.

## 1.3. Projenin Kapsamı

| Kapsam içinde | Kapsam dışında |
|---|---|
| Hasta, hekim, personel ve bölüm kayıtları | Ödeme, fatura ve sigorta işlemleri |
| Randevu takvimi ve günlük hasta akışı | e-Nabız, MEDULA ve e-Reçete bağlantısı |
| Muayene, seanslı tedavi, reçete, epikriz | Laboratuvar ve görüntüleme cihazları |
| Risk kuralları ve yapay zekâ desteği | Tıbbi tanı koyma veya klinik doğrulama |
| Özet paneli, işlem geçmişi, PDF ve Excel çıktıları | Web ve mobil sürüm |

## 1.4. Kullanılacak Teknolojiler

| Alan | Teknoloji | Seçilme nedeni |
|---|---|---|
| Dil ve platform | C#, .NET 10, Windows Forms | Dersin dili; masaüstünde hızlı çalışır |
| Arayüz | DevExpress WinForms 26.1 | Takvim, tablo, grafik ve rapor bileşenleri |
| Veritabanı | PostgreSQL 17 (Docker) | İlişkisel tablo ile `jsonb` sütununu birlikte sunar; çakışmayı kısıtla engeller |
| Veri erişimi | Entity Framework Core 10, Npgsql | Nesneleri tablolara eşler, şema değişikliklerini sürümler |
| Yapay zekâ | Google Gemini, Groq, çevrimdışı kural motoru | Biri yanıt vermezse sıradaki devreye girer |
| Doğrulama | FluentValidation | Kurallar formdan ayrı ve sınanabilir |
| Test | xUnit | İş kuralları gerçek PostgreSQL üzerinde sınanır |
| Kurulum | Inno Setup 6 | Tek `setup.exe` dosyası |

---

# 2. PROJE PLANI

## 2.1. Sistemin Kullanıcıları

| Kullanıcı | Yapabildikleri | Yapamadıkları |
|---|---|---|
| **Yönetici** | Hekim, bölüm, personel ve giriş hesapları; hasta kaydı ve randevu; özet paneli; işlem geçmişi | Muayene, reçete, alerji bilgisi ve yapay zekâ raporlarını göremez |
| **Hekim** | Muayene, tedavi, reçete, epikriz, yapay zekâ; hasta kaydı ve randevu; kendi hastalarının özeti | Yönetim ekranlarını açamaz, başka hekimin kaydını değiştiremez |
| **Hasta Kabul** | Hasta kaydı, randevu, "hasta geldi" işaretleme | Tıbbi bilgileri ve yönetim ekranlarını göremez |

Yetki yalnızca menüde gizlenmez; her servis metodu kendi denetimini yapar.

## 2.2. GANT İş Akış Diyagramı

Tarihler Git geçmişindeki gerçek çalışma günlerinden alınmıştır.

![GANT iş akışı](diagrams/img/01-gantt-is-akisi.png)

## 2.3. İşlevsel İhtiyaçlar (Olmazsa Olmazlar)

| No | İhtiyaç | Karşılayan bölüm |
|---|---|---|
| İ1 | Rol ile oturum açma ve parola değiştirme | Giriş, Ayarlar |
| İ2 | Hasta kaydı, arama, alerji ve ilaç bilgisi | Hastalar, Hasta Kartı |
| İ3 | Randevu verme, taşıma, iptal; çakışmanın engellenmesi | Randevu Takvimi |
| İ4 | Hasta geldi / gelmedi işaretleme | Bugün |
| İ5 | Muayene kaydı, tanı ve bulgular | Muayene penceresi |
| İ6 | Seanslı tedavi planı ve ilerlemesi | Tedavi planı, Seanslar |
| İ7 | Reçete; alerji ve etkileşim denetimi | Reçete penceresi |
| İ8 | Epikriz ve PDF çıktısı | Epikriz sekmesi |
| İ9 | Hekim, bölüm, personel ve hesap yönetimi | Yönetim ekranları |

## 2.4. İşlevsel Olmayan İhtiyaçlar (İlave Özellikler)

| Konu | Çözüm |
|---|---|
| Güvenlik | Parolalar PBKDF2-SHA256 (600.000 tekrar) ile saklanır; 5 hatalı denemede 5 dakika kilit; 10 dakika boşta kalan oturum kilitlenir |
| İzlenebilirlik | İşlem Geçmişi: kim, ne zaman, hangi kaydı açtı veya değiştirdi |
| Gizlilik | Yapay zekâya hastanın adı, kimlik numarası, telefonu ve adresi gönderilmez |
| Süreklilik | İnternet veya anahtar yoksa çevrimdışı kural motoru çalışır |
| Tutarlılık | Aynı kaydı iki kişi değiştirirse ikincisi uyarılır, veri ezilmez |
| Hata yönetimi | Beklenmeyen hata Türkçe gösterilir; ayrıntısı günlük dosyasına yazılır |
| Kullanılabilirlik | Tek tema, Türkçe arayüz, Türkçe harften bağımsız arama |
| Sınanabilirlik | 171 otomatik test |

## 2.5. UML Diyagramları

### Use-Case diyagramı
![Use-Case diyagramı](diagrams/img/02-use-case.png)

### Class diyagramı
![Class diyagramı](diagrams/img/03-class-diagram.png)

Nesne tabanlı programlama ilkelerinin koddaki karşılığı:

| İlke | Örnek |
|---|---|
| **Kapsülleme** | `ClinicalRecord.Status` dışarıdan yazılamaz; yalnızca `Start`, `Suspend`, `Resume`, `Complete` ve `Cancel` ile değişir |
| **Kalıtım** | `BaseEntity → Person → Patient, Doctor, ClinicStaff`; `ClinicalRecord → OutpatientConsultation, MultiSessionTherapyPlan` |
| **Çok biçimlilik** | Süreç çubuğu kaydın türüne bakmadan `GetProcessSteps()` çağırır; muayene üç adım, tedavi planı seans sayısı kadar adım döndürür |
| **Soyutlama** | Arayüz katmanı servislere yalnızca arayüzleri (`IPatientService` gibi) üzerinden erişir |

Kullanılan tasarım desenleri: **State** (tedavi durumları), **Strategy** ve yedekleme zinciri (yapay zekâ motorları),
**Repository** ve **Unit of Work** (veri erişimi), **Template Method** (düzenleme pencerelerinin ortak tabanı),
**Dependency Injection** (nesnelerin kurulması).

### Activity diyagramı
![Activity diyagramı](diagrams/img/04-activity-diagram.png)

### Sequence diyagramı
Hekimin risk kontrolü istemesi:

![Sequence diyagramı](diagrams/img/05-sequence-diagram.png)

### Interaction diyagramı
Reçete yazılması ve PDF üretilmesi:

![Interaction diyagramı](diagrams/img/06-interaction-diagram.png)

---

# 3. PROJE GERÇEKLEŞTİRİLMESİ

Uygulama dört katmandan oluşur. Her katman yalnızca bir altındakini kullanır:

| Katman | Proje | Görevi |
|---|---|---|
| Arayüz | `Clinora.UI` | Pencereler, tema, PDF raporları |
| İş kuralları | `Clinora.Business` | Servisler, yetki, doğrulama, yapay zekâ |
| Veri erişimi | `Clinora.DataAccess` | EF Core eşlemeleri, migration, örnek veri |
| Varlıklar | `Clinora.Entities` | Alan nesneleri ve durum kuralları |

## 3.1. Modüllerin ve Tüm Formların Tasarımı

Görüntüler `scripts/capture-screenshots.ps1` ile çalışan uygulamadan alınmıştır.

### 3.1.1. Açılış ve oturum

**Açılış ekranı (`SplashForm`).** Veritabanı bağlantısını denetler, gerekirse şemayı günceller. Bağlantı kurulamazsa
nedenini söyler ve yeniden denemeyi önerir.

![Açılış ekranı](screenshots/01-splash.png)

**Giriş (`LoginForm`).** Kullanıcı adı ve parola ile oturum açılır. Yanlış kullanıcı adı ile yanlış parola aynı iletiyi
verir; böylece hangi hesabın var olduğu anlaşılmaz.

![Giriş ekranı](screenshots/02-login.png)

**Oturum kilidi (`LockForm`).** 10 dakika işlem yapılmazsa açık pencereler gizlenir ve parola istenir. Yazılmakta olan iş
korunur.

![Oturum kilidi](screenshots/35-kilit.png)

### 3.1.2. Ana pencere ve özet paneli

**Yönetici özet paneli (`MainForm`, `DashboardModule`).** Soldaki menü role göre oluşur; ekranlar sekmede açılır. Panelde
hasta ve randevu sayıları, günlük randevu grafiği, bölüm dağılımı ve oranlar vardır.

![Yönetici özet paneli](screenshots/03-dashboard.png)

**Hekim özet paneli.** Aynı ekran hekimde yalnızca kendi hastalarını ve randevularını gösterir.

![Hekim özet paneli](screenshots/04-dashboard-hekim.png)

### 3.1.3. Hasta kabul ve randevu

**Bugün (`TodayListControl`).** Günün randevuları saat sırasıyla listelenir. Hasta geldiğinde durum buradan işaretlenir.

![Bugün listesi](screenshots/05-bugun.png)

**Hastalar (`PatientListControl`).** Ad, protokol veya kimlik numarasıyla aranır; "ayse" yazınca "Ayşe" bulunur. Satır
açılınca hastanın geçmiş randevuları görünür. Liste PDF ve Excel olarak kaydedilir.

![Hasta listesi](screenshots/06-hastalar.png)

**Hasta kartı (`PatientEditForm`).** Kimlik, iletişim, alerji, kronik hastalık ve kullanılan ilaçlar. Tıbbi sekmeler
yalnızca hekime açıktır.

![Hasta kartı](screenshots/20-hasta-karti.png)

**Doğrulama.** Eksik veya geçersiz alanlar hem listelenir hem alanın yanında işaretlenir.

![Hasta kaydında doğrulama](screenshots/21-hasta-dogrulama.png)

**Randevu takvimi (`SchedulerModule`).** Hekimlerin günü yan yana görünür; randevu sürüklenerek taşınabilir.

![Randevu takvimi](screenshots/07-randevu-takvimi.png)

**Randevu (`AppointmentEditForm`).** Hekim ve tarih seçilince boş saatler listelenir. Çakışma kaydetmeden önce söylenir;
veritabanı kısıtı aynı anda gelen iki kaydı da engeller.

![Randevu penceresi](screenshots/22-randevu.png)

### 3.1.4. Muayene ve tedavi

**Muayene ve Tedavi listesi (`TreatmentListControl`).** Klinik kayıtların türü, durumu ve ilerlemesi.

![Muayene ve tedavi listesi](screenshots/08-muayene-ve-tedavi.png)

**Muayene penceresi (`TreatmentForm`).** Alerji üstte her zaman görünür. Süreç çubuğu kaydın hangi adımda olduğunu
gösterir. Tamamlanan kayıt kilitlenir.

![Muayene penceresi](screenshots/23-muayene.png)

**Yapay zekâ paneli.** Hasta geçmişi özeti, not ayrıştırma, risk kontrolü ve bakım talimatı. Yanıtı hangi motorun verdiği
yazar; sonuç hekim aktarmadan kayda girmez.

![Yapay zekâ paneli](screenshots/24-ai-copilot.png)

**Reçete (`PrescriptionForm`).** İlaç seçildiği anda kurallar çalışır. Örnekte penisilin alerjisi olan hastaya amoksisilin
seçilmiştir. Hekim yine de yazmak isterse gerekçe zorunludur ve kayıtta kalır.

![Reçetede alerji uyarısı](screenshots/25-recete-uyarisi.png)

**Epikriz sekmesi.** Taslak kayıttan oluşturulur, düzenlenir ve PDF olarak kaydedilir.

![Epikriz](screenshots/26-epikriz.png)

**Yeni tedavi planı (`TherapyPlanForm`).** Birden çok seansa yayılan tedavinin hedefi ve seans sayısı.

![Yeni tedavi planı](screenshots/27-yeni-tedavi-plani.png)

**Tedavi planı ve seanslar.** Her seansın durumu ve hastanın bildirdiği ağrı düzeyi birlikte izlenir.

![Tedavi planı](screenshots/28-tedavi-plani.png)

**Seans planlama (`SessionForm`).** Seans, hekimin takvimine randevu olarak eklenir. Kalp pili olan hastada elektroterapi
burada reddedilir.

![Seans planlama](screenshots/29-seans-planla.png)

**Seans sonucu (`SessionResultForm`).** Ağrı düzeyi ve seans notu.

![Seans sonucu](screenshots/30-seans-sonucu.png)

**AI Rapor Geçmişi (`AiReportListControl`).** Saklanan yanıtlar, yanıtlayan motor ve hekim onayı.

![AI rapor geçmişi](screenshots/09-ai-rapor-gecmisi.png)

### 3.1.5. Yönetim

**Hekimler (`DoctorListControl`, `DoctorEditForm`).** Hekim bilgileri, çalışma saatleri ve giriş hesabı.

![Hekim listesi](screenshots/10-hekimler.png)

![Hekim kartı](screenshots/31-hekim-karti.png)

**Bölümler (`DepartmentListControl`, `DepartmentEditForm`).** Bölümün takvimdeki rengi ve varsayılan randevu süresi.

![Bölüm listesi](screenshots/11-bolumler.png)

![Bölüm kartı](screenshots/33-bolum-karti.png)

**Personel (`StaffListControl`, `StaffEditForm`).**

![Personel listesi](screenshots/12-personel.png)

![Personel kartı](screenshots/32-personel-karti.png)

**Giriş hesabı (`AccountForm`).** Yönetici, hekim veya personel için kullanıcı adı ve ilk parola tanımlar.

![Giriş hesabı](screenshots/34-giris-hesabi.png)

**İşlem Geçmişi (`AuditLogControl`).** Girişler, kayıt görüntüleme ve değişiklikler. Değişen alanın adı yazılır; tıbbi
değerin kendisi yazılmaz.

![İşlem geçmişi](screenshots/13-islem-gecmisi.png)

**Ayarlar (`SettingsModule`).** Herkes kendi telefonunu, e-postasını ve parolasını değiştirir. Hekim, yazarken gelen
otomatik öneriyi buradan kapatabilir.

![Ayarlar](screenshots/14-ayarlar.png)

## 3.2. Veritabanı Tasarımı (ER Diyagramı)

![ER diyagramı](diagrams/img/07-er-diagram.png)

Veritabanında 17 tablo vardır. Öne çıkan kararlar:

- **Hibrit yapı:** Sorgulanan bilgiler normal tablolarda, bölüme göre biçimi değişen muayene bulguları ve yapay zekâ
  yanıtları `jsonb` sütunlarındadır.
- **Tek tabloda kalıtım:** Muayene ve tedavi planı `treatments` tablosunu paylaşır; tür `record_type` sütunuyla ayrılır.
- **Çakışma kısıtı:** Aynı hekimin veya hastanın iki randevusu üst üste gelirse PostgreSQL kaydı reddeder.
- **Yumuşak silme:** Silinen kayıt gizlenir, geçmişi bozulmaz.
- **Zaman:** Tarihler UTC saklanır, ekranda yerel saate çevrilir.
- **Sürüm denetimi:** Her satırın sürümü (`xmin`) okunur; aynı kaydı iki kişi değiştirirse ikincisi uyarılır.

## 3.3. Çıktılar ve Raporlar

| Çıktı | Biçim | Nereden |
|---|---|---|
| Reçete | PDF | Muayene → Reçete → **PDF Kaydet** |
| Epikriz | PDF | Muayene → Epikriz → **PDF Kaydet** |
| Listeler | PDF ve Excel | Liste ekranlarındaki dışa aktarma düğmesi |

Reçete ve epikriz DevExpress XtraReport ile üretilir.

![Reçete PDF çıktısı](screenshots/40-pdf-recete.png)

![Epikriz PDF çıktısı](screenshots/41-pdf-epikriz.png)

Üstteki kırmızı satır DevExpress değerlendirme sürümünün eklediği bildirimdir. Reçete resmî e-reçete değildir.

---

# 4. PROJEDE ÖNGÖRÜLEN EKSİKLİKLER

## 4.1. Planlanan ancak eksik kalanlar

- Diş ve eklem hareket açıklığı bulguları kayıtta tutulur, fakat ekrandan düzenlenemez.
- Risk kuralları örnek düzeydedir; klinik olarak doğrulanmamıştır.
- Serbest notta geçen üçüncü kişilerin adları güvenle gizlenemez; bu yüzden yapay zekâya yalnızca kurgusal veri gönderilir.
- Özet paneli ve bazı klinik sorgular kayıtları belleğe alır; çok büyük veride yavaşlayabilir.
- Uygulama tek klinik içindir.

## 4.2. Projeyi zenginleştirecek modüller

- Ödeme ve fatura takibi
- Randevu hatırlatması (SMS veya e-posta)
- Laboratuvar sonuçlarının eklenmesi
- e-Reçete ve e-Nabız bağlantısı
- Hastanın kendi randevusunu alabileceği web veya mobil uygulama
- Birden çok şube desteği

---

# 5. PROJE TESLİMİ

Proje kaynak kodlarıyla ve `Clinora-Setup-1.2.exe` kurulum dosyasıyla teslim edilir. Uygulama veritabanını Docker içinde
çalıştırdığı için bilgisayarda Docker Desktop kurulu ve açık olmalıdır.

**1. Bilgiler:** Gereksinimler okunur, **Sonraki** seçilir.
![Bilgiler](kurulum/01-bilgiler.png)

**2. Konum:** Önerilen klasör kullanılabilir.
![Konum](kurulum/02-konum.png)

**3. Kısayol:** İstenirse masaüstü kısayolu eklenir.
![Kısayol](kurulum/03-kisayol.png)

**4. Demo parolası:** Örnek hesapların parolası burada belirlenir.
![Demo parolası](kurulum/04-demo-parolasi.png)

**5. Kurulum:** Özet denetlenir, **Kur** seçilir.
![Kurulmaya hazır](kurulum/05-hazir.png)

**6. Bitiş:** Clinora açılır; ilk açılışta veritabanı hazırlanır.
![Kurulum tamamlandı](kurulum/06-kuruldu.png)

**7. Giriş:** `admin`, `kabul` veya `dr.aydin` kullanıcı adı ve 4. adımdaki parola ile oturum açılır.
![Giriş](kurulum/07-giris.png)

**8. Kaldırma:** Windows Ayarlar'dan kaldırılır; kayıtların silinip silinmeyeceği sorulur.
![Kaldırma](kurulum/08-kaldirma.png)

Kaynak koddan çalıştırma ve sorun giderme: [KURULUM_REHBERI.md](KURULUM_REHBERI.md).
Kaynak kod: <https://github.com/enesaladagg/Clinora>

---

# 6. SONUÇ

## Projenin genel değerlendirmesi

**Artıları**
- Güvenlik kuralları yapay zekâdan bağımsızdır; yapay zekâ bir riski silemez veya düşüremez.
- Yetki, doğrulama ve durum kuralları arayüzden ayrıdır ve otomatik testlerle sınanır.
- İnternet kesilse de uygulama çalışmayı sürdürür.
- Kim hangi kaydı açtı veya değiştirdi, izlenebilir.

**Eksileri**
- Kurulum için Docker Desktop gerekir.
- DevExpress değerlendirme sürümü süreyle sınırlıdır ve PDF'lere bildirim ekler.
- Klinik kurallar gerçek hastada kullanılacak düzeyde değildir.

**Tercih edilme sebebi**
Tek muayene ile seanslı tedaviyi aynı kayıt yapısında birleştirir; ilaç ve işlem risklerini karar anında gösterir.

## Projenin geliştirme süresi boyunca katkısı

[DOLDURUN: Bu bölüm sizin kendi deneyiminizdir. Yol gösterici sorular: Hangi nesne tabanlı ilkeyi bu projede gerçekten
anladınız? En çok hangi hatada zorlandınız, nasıl çözdünüz? Bugün baştan başlasanız neyi farklı yapardınız?]

---

# 7. KAYNAKLAR

1. Microsoft, *C# ve .NET belgeleri*. <https://learn.microsoft.com/dotnet/>
2. Microsoft, *Windows Forms belgeleri*. <https://learn.microsoft.com/dotnet/desktop/winforms/>
3. Microsoft, *Entity Framework Core belgeleri*. <https://learn.microsoft.com/ef/core/>
4. DevExpress, *WinForms Controls Documentation*. <https://docs.devexpress.com/WindowsForms/>
5. PostgreSQL Global Development Group, *PostgreSQL 17 Documentation*. <https://www.postgresql.org/docs/17/>
6. Npgsql, *EF Core Provider belgeleri*. <https://www.npgsql.org/efcore/>
7. Google, *Gemini API belgeleri*. <https://ai.google.dev/gemini-api/docs>
8. Groq, *API belgeleri*. <https://console.groq.com/docs>
9. FluentValidation belgeleri. <https://docs.fluentvalidation.net/>
10. xUnit.net belgeleri. <https://xunit.net/>
11. Docker belgeleri. <https://docs.docker.com/>
12. Inno Setup belgeleri. <https://jrsoftware.org/ishelp/>
13. Mermaid, *diyagram aracı*. <https://mermaid.js.org/>
14. OWASP, *Password Storage Cheat Sheet*. <https://cheatsheetseries.owasp.org/cheatsheets/Password_Storage_Cheat_Sheet.html>
15. Anthropic, *Claude Code*: geliştirme, inceleme ve belgelerin hazırlanmasında yardımcı araç olarak kullanıldı. <https://claude.com/claude-code>

[DOLDURUN: yararlandığınız başka video, GitHub deposu veya ders notu varsa ekleyin]
