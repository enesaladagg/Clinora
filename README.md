<img src="docs/logo.png" alt="Clinora logosu" width="96">

# Clinora

Klinik Yönetimi, Tedavi Süreci Takibi ve Yapay Zeka Destek Otomasyonu.

## Durum

| Faz | Kapsam | Durum |
|---|---|---|
| 0 | Mimari blueprint ([docs/Faz0-Blueprint.md](docs/Faz0-Blueprint.md)) | Tamam |
| 1 | Domain, PostgreSQL persistence, seed data | Tamam |
| 2 | Business logic ve 3 katmanlı AI motoru | Tamam (Gemini ve Groq 7 Aralık 2026 tarihinde canlı anahtarla sınandı) |
| 3 | DevExpress shell, login, ana modüller | Tamam |
| 4 | Randevu takvimi, tedavi süreci, AI Copilot | Tamam |
| 5 | Dashboard, [final denetim](docs/Final-Denetim.md), [jüri rehberi](docs/Juri-Sunum-Rehberi.md) | Tamam |

Arayüzde giriş, özet paneli, hasta, randevu takvimi, muayene ve seanslı tedavi, reçete, AI Copilot,
AI rapor geçmişi, hekim, bölüm ve personel ekranları vardır. Reçete ve epikriz PDF olarak kaydedilebilir;
AI Copilot muayene öncesi hasta geçmişini özetler.

## DevExpress

Paketler nuget.org'dan gelir; installer kurmak gerekmez. Derlemedeki `DX1000` uyarısı
"değerlendirme sürümü" bildirimidir: trial anahtarıyla da görünür ve derlemeyi durdurmaz. Trial 30
gündür ve yalnızca değerlendirme içindir; uygulama dağıtılamaz (<https://devexpress.com/DX1000>).

## AI anahtarları (isteğe bağlı)

Anahtar yoksa uygulama çevrimdışı kural motoruyla çalışır. Anahtarlar dosyaya yazılmaz;
environment variable olarak verilir: `Ai__Gemini__ApiKey` ve `Ai__Groq__ApiKey`.
Ücretsiz katmanlara yalnızca kurgusal demo verisi gönderilmelidir.

## Kullanılan teknolojiler

| Alan | Teknoloji |
|---|---|
| Dil ve platform | C#, .NET 10, Windows Forms |
| Arayüz | DevExpress WinForms 26.1 (WXI teması) |
| Veritabanı | PostgreSQL 17 (Docker), jsonb sütunları |
| Veri erişimi | Entity Framework Core 10, Npgsql, Repository ve Unit of Work |
| Yapay zeka | Google Gemini ve Groq API (HttpClient), çevrimdışı kural motoru |
| Doğrulama ve test | FluentValidation, xUnit |

## Gereksinimler

- .NET SDK 10.0.4xx
- Docker Desktop (açık olmalı)
- Visual Studio 2026

## Çalıştırma

**Tek tık:** `Clinora-Baslat.cmd` dosyasına çift tıklayın; Docker Desktop'ı, veritabanını ve
uygulamayı sırayla başlatır. İlk çalıştırmada sizden demo hesapları için bir parola ister.

## Parolalar ve yerel ayarlar

Depoda parola, bağlantı dizesi veya API anahtarı bulunmaz. `Kurulum.ps1` iki yerel dosya oluşturur ve
ikisi de Git'e eklenmez:

- `.env`: veritabanı için rastgele üretilen parola (docker compose okur).
- `src/Clinora.UI/appsettings.Local.json`: bağlantı dizesi ve demo hesaplarının parolası.

## Veritabanı ve kayıtlar

Uygulama, Docker içindeki PostgreSQL'e bağlanır (`127.0.0.1:5432`, veritabanı `clinora`). Veriler
`clinora_clinora-pgdata` adlı volume'de kalıcıdır; uygulamayı veya container'ı kapatmak silmez.
Bağlantı ayarı `src/Clinora.UI/appsettings.Local.json` dosyasındadır.

Yeni hekim veya personelin sisteme girebilmesi için yönetici, ilgili listede kaydı seçip
**Giriş Hesabı** düğmesiyle kullanıcı adı ve parola tanımlar. Herkes kendi telefon, e-posta ve
parolasını şeritteki **Ayarlar** düğmesinden (ya da soldaki Hesap menüsünden) değiştirebilir.

### Adım adım

Yerel ayarları bir kez oluşturun:

```powershell
.\Kurulum.ps1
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

Portları veya parolaları değiştirmek için `.env` dosyasını düzenleyin. Var olan bir veritabanının
parolası `.env` değiştirilince kendiliğinden değişmez.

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
