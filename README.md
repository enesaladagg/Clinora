<img src="docs/logo.png" alt="Clinora logosu" width="96">

# Clinora

Klinik Yönetimi, Tedavi Süreci Takibi ve Yapay Zeka Destek Otomasyonu.

Nesne Tabanlı Programlama dersi dönem projesi. Bir polikliniğin hasta kabulünden tedavinin
tamamlanmasına kadar olan işlerini tek bir masaüstü uygulamasında toplar.

![Özet paneli](docs/ekranlar/ozet-paneli.png)

## Neler yapıyor?

- **Hasta kabul:** hasta kaydı (alerji, kronik hastalık, kullanılan ilaçlar), randevu takvimi,
  çakışan randevunun engellenmesi, günün randevularını gösteren **Bugün** listesi. Araç
  çubuğundaki kutudan her ekranda hasta aranır; arama Türkçe harflerden bağımsızdır ("ayse" Ayşe'yi bulur).
- **Muayene ve tedavi:** poliklinik muayenesi, seanslı tedavi planı ve süreç çubuğu, reçete,
  epikriz; reçete ve epikriz PDF olarak kaydedilir.
- **Güvenlik kuralları:** alerjisi olan hastaya riskli ilaç seçilir seçilmez uyarı; kalp pili olan
  hastaya elektroterapi gibi işlemler engellenir.
- **Yapay zeka:** not ayrıştırma, risk kontrolü, bakım talimatı ve hasta geçmişi özeti. Muayene
  açılınca hasta özeti arka planda hazırlanır, hekim not yazarken canlı öneri gelir. Gemini →
  Groq → çevrimdışı kural motoru sırasıyla çalışır; ekranda yanıtı hangi motorun verdiği yazar.
  Sonuç hekim aktarmadan kayda girmez.
- **Yönetim:** hekim, bölüm, personel ve giriş hesapları; rolüne göre özet paneli (hekim yalnızca
  kendi hastalarını ve randevularını görür); herkes için **Ayarlar**.
- **Güvenlik:** rol bazlı yetki servis katmanında, işlem geçmişi, boşta kalan oturumun kilitlenmesi.

| Yetki | Yönetici | Hekim | Hasta Kabul |
|---|:---:|:---:|:---:|
| Hasta kaydı ve randevu | ✓ | ✓ | ✓ |
| Alerji, hastalık, ilaç bilgisi | | ✓ | |
| Muayene, tedavi, reçete | | ✓ | |
| Yapay zekâ ve AI raporları | | ✓ | |
| Özet paneli | ✓ | ✓ (kendi hastaları) | |
| Hekim, bölüm, personel, hesaplar | ✓ | | |
| İşlem geçmişi | ✓ | | |

| Muayene ekranı | Reçete uyarısı |
|---|---|
| ![Muayene ekranı](docs/ekranlar/muayene.png) | ![Reçete uyarısı](docs/ekranlar/recete-uyarisi.png) |

Ekran görüntülerindeki tüm kişi verileri kurgusaldır. Ayrıntılı tasarım ve denetim için
[docs/Final-Denetim.md](docs/Final-Denetim.md), sunum ve demo akışı için
[docs/Juri-Sunum-Rehberi.md](docs/Juri-Sunum-Rehberi.md). İlk tasarım belgesi
[docs/Faz0-Blueprint.md](docs/Faz0-Blueprint.md) tarihsel kayıt olarak duruyor.

**Test:** 161 otomatik test (`dotnet test Clinora.slnx`): iş kuralları gerçek PostgreSQL üzerinde, PDF çıktıları ve pencere katmanı ayrı projede. Elle denetim listesi: [docs/QA_TEST_CHECKLIST.md](docs/QA_TEST_CHECKLIST.md).

## DevExpress

Paketler nuget.org'dan gelir; installer kurmak gerekmez. Derlemedeki `DX1000` uyarısı
"değerlendirme sürümü" bildirimidir: trial anahtarıyla da görünür ve derlemeyi durdurmaz. Trial 30
gündür ve yalnızca değerlendirme içindir; uygulama dağıtılamaz (<https://devexpress.com/DX1000>).

## AI anahtarları (isteğe bağlı)

Anahtar yoksa uygulama çevrimdışı kural motoruyla çalışır. Anahtarlar dosyaya yazılmaz;
environment variable olarak verilir: `Ai__Gemini__ApiKey` ve `Ai__Groq__ApiKey`.
Ücretsiz katmanlara yalnızca kurgusal demo verisi gönderilmelidir.

Gemini yanıt vermeden önce düşündüğü için yavaş olabilir: 30 saniyede yanıt gelmezse, hata verirse
ya da istek sınırına takılırsa istek Groq'a geçer. Zaman sınırları
`src/Clinora.UI/appsettings.json` içindeki `TimeoutSeconds` değerleridir.

## Kullanılan teknolojiler

| Alan | Teknoloji |
|---|---|
| Dil ve platform | C#, .NET 10, Windows Forms |
| Arayüz | DevExpress WinForms 26.1 (WXI teması) |
| Veritabanı | PostgreSQL 17 (Docker), jsonb sütunları |
| Veri erişimi | Entity Framework Core 10, Npgsql, Repository ve Unit of Work |
| Yapay zeka | Google Gemini ve Groq API (HttpClient), çevrimdışı kural motoru |
| Doğrulama ve test | FluentValidation, xUnit |

## Kurulum paketi

Setup ile kurulum, ekran görüntüleri ve sorun giderme: [docs/KURULUM_REHBERI.md](docs/KURULUM_REHBERI.md).
Paket `scripts\build-installer.ps1` ile üretilir; DevExpress değerlendirme sürümünü içerdiği için depoda yoktur.
Gantt, UML ve ER diyagramları [docs/diagrams](docs/diagrams) klasöründedir.

## Gereksinimler

- Windows 10 veya 11 (64 bit)
- .NET SDK 10.0.400 veya üstü (`global.json` bunu ister)
- Docker Desktop (WSL 2 ve sanallaştırma açık olmalı)
- İlk derlemede internet: NuGet paketleri, DevExpress dahil, nuget.org'dan iner
- İsteğe bağlı: Visual Studio 2026

## Çalıştırma

Depoyu indirin:

```powershell
git clone https://github.com/enesaladagg/Clinora.git
```

**Tek tık:** `Clinora-Baslat.cmd` dosyasına çift tıklayın; Docker Desktop'ı, veritabanını ve
uygulamayı sırayla başlatır. İlk çalıştırmada sizden demo hesapları için bir parola ister.
Docker Desktop kapalıysa açılmasını bekler.

5432 portunu başka bir PostgreSQL kullanıyorsa kurulum boş bir port (5433, 5434 ...) seçer ve hem
`.env` hem bağlantı dizesi ona göre yazılır.

## Parolalar ve yerel ayarlar

Depoda parola, bağlantı dizesi veya API anahtarı bulunmaz. `Kurulum.ps1` iki yerel dosya oluşturur ve
ikisi de Git'e eklenmez:

- `.env`: veritabanı için rastgele üretilen parola (docker compose okur).
- `src/Clinora.UI/appsettings.Local.json`: bağlantı dizesi ve demo hesaplarının parolası.

Elle kurmak isterseniz `src/Clinora.UI/appsettings.example.json` dosyasını `appsettings.Local.json` adıyla
kopyalayıp doldurun. Her ayar environment variable ile de verilebilir (`ConnectionStrings__ClinicDb` gibi).
Beklenmeyen hataların ayrıntısı `%LOCALAPPDATA%\Clinora\logs` klasörüne yazılır ve 30 gün tutulur.

## Veritabanı ve kayıtlar

Uygulama, Docker içindeki PostgreSQL'e bağlanır (`127.0.0.1:5432`, veritabanı `clinora`). Veriler
`clinora_clinora-pgdata` adlı volume'de kalıcıdır; uygulamayı veya container'ı kapatmak silmez.
Bağlantı ayarı `src/Clinora.UI/appsettings.Local.json` dosyasındadır.

Yeni hekim veya personelin sisteme girebilmesi için yönetici, ilgili listede kaydı seçip
**Giriş Hesabı** düğmesiyle kullanıcı adı ve parola tanımlar. Herkes kendi telefon, e-posta ve
parolasını başlık çubuğunda adına tıklayınca açılan menüdeki **Hesap Ayarları**'ndan (ya da soldaki
Hesap menüsünden) değiştirebilir. Oturumu kapatma da aynı menüdedir.

### Adım adım

Yerel ayarları bir kez oluşturun (betik imzasız olduğu için yürütme ilkesi yalnızca bu komut için
açılır; zip olarak indirdiyseniz de çalışır):

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Kurulum.ps1
```

PostgreSQL'i başlatın:

```powershell
docker compose up -d --wait postgres
```

Derleyin:

```powershell
dotnet build Clinora.slnx
```

Uygulamayı açın (veritabanı ilk açılışta hazırlanır):

```powershell
dotnet run --project src/Clinora.UI
```

Visual Studio'da `Clinora.slnx` açıp `Clinora.UI` projesini başlangıç projesi yaparak da çalıştırabilirsiniz.

Testleri çalıştırın (geçici veritabanı oluşturup sonunda siler):

```powershell
dotnet test Clinora.slnx
```

İsteğe bağlı pgAdmin (<http://localhost:5050>):

```powershell
docker compose --profile tools up -d
```

Portu veya parolayı sonradan değiştirirseniz `.env` ile `src/Clinora.UI/appsettings.Local.json`
içindeki bağlantı dizesini birlikte güncelleyin; ikisi kendiliğinden eşitlenmez. En kolayı iki dosyayı
silip `Kurulum.ps1`'i yeniden çalıştırmaktır. Var olan bir veritabanının parolası `.env` değiştirilince
kendiliğinden değişmez.

## Demo hesapları

Kullanıcı adları: `admin`, `kabul`, `kabul2`, `dr.aydin`, `dr.sahin`, `dr.arslan`. Ortak parola,
kurulumda sizin belirlediğiniz demo parolasıdır; yalnızca boş veritabanı ilk kez doldurulurken kullanılır.
Tüm kişi verileri kurgusaldır.

## Demo senaryo hastaları

| Hasta | Profil | Gösterilecek risk |
|---|---|---|
| Ayşe Yılmaz | Penisilin alerjisi | Amoksisilin reçetesi |
| Mehmet Kaya | Astım | Non-selektif beta bloker |
| Fatma Demir | Atriyal fibrilasyon, varfarin | NSAİİ reçetesi |
| Ali Çelik | Kalp pili | TENS / elektroterapi |

## Migration

Yeni migration eklemek için:

```powershell
dotnet tool restore
```

```powershell
dotnet ef migrations add <Ad> --project src/Clinora.DataAccess
```

`InitialCreate` içindeki elle yazılmış SQL bloğu (randevu çakışma constraint'leri ve JSON index'leri)
EF tarafından üretilmez; migration yeniden oluşturulursa elle geri eklenmelidir.
