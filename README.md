<div align="center">

<img src="docs/logo.png" alt="Clinora logosu" width="96">

# Clinora

**Hasta kabulünden tedavinin sonuna kadar bir polikliniğin işleri tek masaüstü uygulamasında.**

![.NET 10](https://img.shields.io/badge/.NET-10-512BD4)
![DevExpress WinForms 26.1](https://img.shields.io/badge/DevExpress_WinForms-26.1-FF7200)
![PostgreSQL 17](https://img.shields.io/badge/PostgreSQL-17-4169E1)
![EF Core 10](https://img.shields.io/badge/EF_Core-10-6DB33F)
![Testler: 170](https://img.shields.io/badge/testler-170_ge%C3%A7ti-0F766E)

[Ekranlar](#ekranlar) · [Çalıştırma](#çalıştırma) · [Mimari](#mimari) · [Belgeler](#belgeler)

</div>

![Özet paneli](docs/screenshots/03-dashboard.png)

Fırat Üniversitesi YMH219 Nesne Tabanlı Programlama dersi dönem projesidir. Görüntülerdeki tüm kişi verileri kurgusaldır;
uygulama gerçek hastalarla kullanılmak için hazırlanmadı.

## Öne çıkanlar

- **Tek kayıt, iki tedavi biçimi.** Tek muayene ile çok seanslı tedavi aynı süreç çubuğunda ilerler.
- **Risk, seçim anında görünür.** Penisilin alerjisi olan hastaya amoksisilin seçilince uyarı hemen çıkar; kalp pili olan
  hastaya elektroterapi planlanamaz.
- **Yapay zekâ önerir, hekim karar verir.** Gemini yanıt vermezse Groq, o da olmazsa çevrimdışı kural motoru devreye girer.
  Kuralların bulduğu riski yapay zekâ silemez.
- **Çakışan randevu iki kez engellenir.** Uygulama boş saatleri gösterir, PostgreSQL kısıtı aynı anda gelen iki kaydı da reddeder.
- **Kim ne yaptı, bellidir.** Girişler, kayıt görüntüleme ve değişiklikler işlem geçmişinde; tıbbi değerin kendisi yazılmaz.
- **PDF çıktıları.** Reçete, epikriz ve listeler.

## Ekranlar

| | |
|---|---|
| ![Randevu takvimi](docs/screenshots/07-randevu-takvimi.png)<br>**Randevu takvimi:** hekimler yan yana, sürükleyerek taşıma | ![Muayene](docs/screenshots/23-muayene.png)<br>**Muayene:** alerji hep üstte, süreç çubuğu altında |
| ![Reçete uyarısı](docs/screenshots/25-recete-uyarisi.png)<br>**Reçete:** alerji uyarısı ilaç seçilir seçilmez | ![Yapay zekâ paneli](docs/screenshots/24-ai-copilot.png)<br>**Yapay zekâ paneli:** yanıtı hangi motorun verdiği yazar |
| ![Tedavi planı](docs/screenshots/28-tedavi-plani.png)<br>**Seanslı tedavi:** seanslar ve ağrı düzeyi | ![İşlem geçmişi](docs/screenshots/13-islem-gecmisi.png)<br>**İşlem geçmişi:** yalnızca yöneticiye açık |

Bütün pencereler ve açıklamaları [rapor taslağında](docs/RAPOR_TASLAGI.md#31-modüllerin-ve-tüm-formların-tasarımı).

## Roller

| Yetki | Yönetici | Hekim | Hasta Kabul |
|---|:---:|:---:|:---:|
| Hasta kaydı ve randevu | ✓ | ✓ | ✓ |
| Alerji, hastalık, ilaç bilgisi | | ✓ | |
| Muayene, tedavi, reçete | | ✓ | |
| Yapay zekâ ve AI raporları | | ✓ | |
| Özet paneli | ✓ | ✓ (kendi hastaları) | |
| Hekim, bölüm, personel, hesaplar | ✓ | | |
| İşlem geçmişi | ✓ | | |

Yetki menüde gizlenmekle kalmaz; servis katmanında da denetlenir.

## Mimari

```text
Clinora
├── src
│   ├── Clinora.UI           Pencereler, tema, PDF raporları (DevExpress)
│   ├── Clinora.Business     Servisler, yetki, doğrulama, yapay zekâ zinciri
│   ├── Clinora.DataAccess   EF Core, migration, örnek veri
│   └── Clinora.Entities     Alan nesneleri ve durum kuralları
├── tests                    İş kuralları (gerçek PostgreSQL) ve PDF / pencere testleri
├── docs                     Rapor, diyagramlar, ekran görüntüleri, rehberler
├── installer                Kurulum paketi tanımı
└── scripts                  Kurulum, diyagram ve ekran görüntüsü betikleri
```

Arayüz veritabanına doğrudan erişemez; bunu derleyici engeller. Tedavi durumları **State**, yapay zekâ motorları
**Strategy** deseniyle, veri erişimi **Repository** ve **Unit of Work** ile kuruldu.

## Belgeler

| Belge | İçerik |
|---|---|
| [Rapor taslağı](docs/RAPOR_TASLAGI.md) | Ders şablonuna göre proje raporu |
| [Diyagramlar](docs/diagrams/img) | Gantt, UML ve ER |
| [Kurulum rehberi](docs/KURULUM_REHBERI.md) | Setup ile resimli kurulum, sorun giderme |
| [QA kontrol listesi](docs/QA_TEST_CHECKLIST.md) | Otomatik testlerin kapsamı ve elle denetim |
| [Denetim](docs/Final-Denetim.md) | Doğrulananlar ve bilinen sınırlar |
| [Sunum rehberi](docs/Juri-Sunum-Rehberi.md) | Demo akışı ve olası sorular |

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

## Ekran görüntülerini yenileme

Görüntüler çalışan uygulamadan, ayrı bir örnek veritabanıyla alınır; `clinora` veritabanına dokunulmaz:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\capture-screenshots.ps1
```

## DevExpress

Paketler nuget.org'dan gelir; ayrıca kurulum gerekmez. Derlemedeki `DX1000` uyarısı değerlendirme sürümü bildirimidir ve
derlemeyi durdurmaz. Trial 30 gündür, uygulama dağıtılamaz (<https://devexpress.com/DX1000>). Bu yüzden
`scripts\build-installer.ps1` ile üretilen kurulum paketi depoda yoktur.

## AI anahtarları (isteğe bağlı)

Anahtar yoksa çevrimdışı kural motoru çalışır. Anahtarlar dosyaya değil, ortam değişkenine yazılır: `Ai__Gemini__ApiKey`
ve `Ai__Groq__ApiKey`. Ücretsiz katmanlara yalnızca kurgusal veri gönderin. Zaman sınırları (Gemini 30, Groq 15 saniye)
`src/Clinora.UI/appsettings.json` içindedir.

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

---

**Ders:** YMH 219 – Nesne Tabanlı Programlama  ·  **Öğrenci:** Enes ALADAĞ
