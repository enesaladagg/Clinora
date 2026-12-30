<div align="center">

<img src="docs/logo.png" alt="Clinora logosu" width="96">

# Clinora

**Hasta kabulünden tedavinin sonuna kadar bir polikliniğin işleri tek masaüstü uygulamasında.**

![.NET 10](https://img.shields.io/badge/.NET-10-512BD4)
![DevExpress WinForms 26.1](https://img.shields.io/badge/DevExpress_WinForms-26.1-FF7200)
![PostgreSQL 17](https://img.shields.io/badge/PostgreSQL-17-4169E1)
![EF Core 10](https://img.shields.io/badge/EF_Core-10-6DB33F)
![Testler: 221](https://img.shields.io/badge/testler-221_ge%C3%A7ti-0F766E)

[Ekranlar](#ekranlar) · [Çalıştırma](#çalıştırma) · [Mimari](#mimari) · [Diyagramlar](#diyagramlar) · [Belgeler](#belgeler)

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
- **Tetkik sonucu tek başına kalmaz.** Sınır dışı değer kırmızıdır; aynı tetkikin önceki sonuçları grafikte yan yana durur. Hekimin bekleyen sonuçları menüdeki **Laboratuvar** ve **Görüntüleme** ekranlarında listelenir.
- **Görüntüleme istemi güvenlik sorusuyla başlar.** Kalp pili olan hastaya MR, gebelik olasılığında röntgen veya tomografi ancak yazılı gerekçeyle istenir. Rapor ve çekim görüntüleri muayenenin içindedir.
- **Çakışan randevu iki kez engellenir.** Uygulama boş saatleri gösterir, PostgreSQL kısıtı aynı anda gelen iki kaydı da reddeder.
- **Kim ne yaptı, bellidir.** Girişler, kayıt görüntüleme ve değişiklikler işlem geçmişinde; tıbbi değerin kendisi yazılmaz.
- **PDF çıktıları.** Reçete, epikriz, tetkik sonucu, görüntüleme raporu ve listeler.

## Ekranlar

| | |
|---|---|
| ![Randevu takvimi](docs/screenshots/07-randevu-takvimi.png)<br>**Randevu takvimi:** hekimler yan yana, sürükleyerek taşıma | ![Muayene](docs/screenshots/23-muayene.png)<br>**Muayene:** alerji hep üstte, süreç çubuğu altında |
| ![Reçete uyarısı](docs/screenshots/25-recete-uyarisi.png)<br>**Reçete:** alerji uyarısı ilaç seçilir seçilmez | ![Yapay zekâ paneli](docs/screenshots/24-ai-copilot.png)<br>**Yapay zekâ paneli:** öneri hekim onaylamadan kayda girmez |
| ![Tedavi planı](docs/screenshots/28-tedavi-plani.png)<br>**Seanslı tedavi:** seanslar ve ağrı düzeyi | ![İşlem geçmişi](docs/screenshots/13-islem-gecmisi.png)<br>**İşlem geçmişi:** yalnızca yöneticiye açık |
| ![Tetkikler](docs/screenshots/36-tetkikler.png)<br>**Tetkikler:** sınır dışı değerler ve zaman içindeki değişim | ![Epikriz](docs/screenshots/26-epikriz.png)<br>**Epikriz:** taslağı hazır gelir, PDF olarak kaydedilir |
| ![Görüntüleme raporu](docs/screenshots/44-goruntuleme-raporu.png)<br>**Görüntüleme raporu:** bulgular, sonuç ve çekim görüntüsü bir arada | ![Görüntüleme istemi](docs/screenshots/43-goruntuleme-iste.png)<br>**Görüntüleme istemi:** uyarıya rağmen istenecekse gerekçe zorunlu |

Bütün pencereler: [ekranlar](docs/ekranlar.md).

## Roller

| Yetki | Yönetici | Hekim | Hasta Kabul |
|---|:---:|:---:|:---:|
| Yeni hasta kaydı | ✓ | | ✓ |
| Hasta kartını düzenleme | ✓ | ✓ | ✓ |
| Randevu | ✓ | ✓ (kendi hastaları) | ✓ |
| Alerji, hastalık, ilaç bilgisi | | ✓ | |
| Muayene, tetkik, görüntüleme, tedavi, reçete | | ✓ | |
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
├── docs                     Diyagramlar, ekran görüntüleri, rehberler
├── installer                Kurulum paketi tanımı
└── scripts                  Kurulum, diyagram ve ekran görüntüsü betikleri
```

Arayüz veritabanına doğrudan erişemez; bunu derleyici engeller. Tedavi durumları **State**, yapay zekâ motorları
**Strategy** deseniyle, veri erişimi **Repository** ve **Unit of Work** ile kuruldu.

### DevExpress bileşenleri

| İş | Bileşen |
|---|---|
| Ana pencere | `RibbonForm`, `AccordionControl`, `DocumentManager` |
| Listeler ve alt satırlar | `GridControl`, `GridView` |
| Formlar | `LayoutControl`, `SearchLookUpEdit`, `DateEdit` |
| Randevu takvimi | `SchedulerControl`, `DateNavigator` |
| Tedavi süreci ve epikriz | `StepProgressBar`, `RichEditControl` |
| Özet paneli ve değişim grafikleri | `ChartControl`, `GaugeControl` |
| Yapay zekâ paneli | `FlyoutPanel`, `ProgressPanel` |
| PDF çıktıları | `XtraReport` |

## Diyagramlar

| Sınıf diyagramı | Veritabanı (ER) diyagramı |
|:---:|:---:|
| <a href="docs/diagrams/img/03-class-diagram.png"><img src="docs/diagrams/img/03-class-diagram.png" alt="Sınıf diyagramı" width="420"></a> | <a href="docs/diagrams/img/07-er-diagram.png"><img src="docs/diagrams/img/07-er-diagram.png" alt="ER diyagramı" width="420"></a> |

Gantt, use-case, aktivite, sıralama ve etkileşim diyagramları: [bütün diyagramlar](docs/diagrams/README.md).

## Belgeler

| Belge | İçerik |
|---|---|
| [Diyagramlar](docs/diagrams/README.md) | Gantt, UML ve ER; açıklamalarıyla |
| [Ekranlar](docs/ekranlar.md) | Bütün pencerelerin görüntüsü |
| [Kurulum](docs/kurulum.md) | Setup ile resimli kurulum, sorun giderme |
| [Geliştirme](docs/gelistirme.md) | Adım adım derleme, yerel ayarlar, migration |
| [Sunum](docs/sunum/Clinora-Sunum.pdf) | 25 slayt, PDF; [PowerPoint dosyası](docs/sunum/Clinora-Sunum.pptx) |
| [Test listesi](docs/test-listesi.md) | Otomatik testler, elle denetim, bilinen sınırlar |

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

Komut satırından derleme, testler ve yerel ayarlar: [Geliştirme](docs/gelistirme.md). Setup dosyasıyla kurulum:
[Kurulum](docs/kurulum.md).

5432 portunu başka bir PostgreSQL kullanıyorsa kurulum boş bir port (5433, 5434 ...) seçer ve hem
`.env` hem bağlantı dizesi ona göre yazılır.

## Demo hesapları

**Örnek parola:** `Klinik2026!` (bütün demo hesapları için ortak)

| Kullanıcı adı | Rol |
|---|---|
| `admin` | Yönetici |
| `kabul`, `kabul2` | Hasta kabul |
| `dr.aydin`, `dr.sahin`, `dr.arslan` | Hekim |

Uygulama hazır bir parolayla gelmez: ilk kurulumda sorulduğunda bu parolayı veya kendi belirlediğiniz bir parolayı yazın.
Parola yalnızca boş veritabanı ilk kez doldurulurken kullanılır. Tüm kişi verileri kurgusaldır.

## Demo senaryo hastaları

| Hasta | Profil | Gösterilecek risk |
|---|---|---|
| Ayşe Yılmaz | Penisilin alerjisi | Amoksisilin reçetesi |
| Mehmet Kaya | Astım | Non-selektif beta bloker |
| Fatma Demir | Atriyal fibrilasyon, varfarin | NSAİİ reçetesi |
| Ali Çelik | Kalp pili | TENS / elektroterapi |

## DevExpress

Paketler nuget.org'dan gelir; ayrıca kurulum gerekmez. Derlemedeki `DX1000` uyarısı değerlendirme sürümü bildirimidir ve
derlemeyi durdurmaz. Trial 30 gündür, uygulama dağıtılamaz (<https://devexpress.com/DX1000>). Bu yüzden
`scripts\build-installer.ps1` ile üretilen kurulum paketi depoda yoktur.

## AI anahtarları (isteğe bağlı)

Anahtar yoksa çevrimdışı kural motoru çalışır. Anahtarlar dosyaya değil, ortam değişkenine yazılır: `Ai__Gemini__ApiKey`
ve `Ai__Groq__ApiKey`. Ücretsiz katmanlara yalnızca kurgusal veri gönderin. Zaman sınırları (Gemini 5, Groq 15 saniye)
`src/Clinora.UI/appsettings.json` içindedir.

---

**Ders:** YMH 219 – Nesne Tabanlı Programlama  ·  **Öğrenci:** Enes ALADAĞ
