# Geliştirme

Kodu derlemek, sınamak ve değiştirmek isteyenler için. Yalnızca çalıştırmak için [README](../README.md#çalıştırma) yeterlidir.

## Adım adım çalıştırma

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

## Örnek verileri yenileme

Örnek randevular veritabanının ilk kurulduğu güne göre üretilir ve zamanla geçmişte kalır. Bugüne göre yeniden kurmak
için Clinora'yı kapatıp `scripts/Ornek-Veriyi-Yenile.cmd` dosyasını çift tıklayın. Bütün kayıtlar silinir; elle eklenen
hasta varsa betik önce uyarır. Öncesinde `yedek/` klasörüne yedek alınır (son beşi tutulur), kurulum başarısız olursa
eski kayıtlar kendiliğinden geri gelir. Son yedeğe dönmek için:

```powershell
powershell -ExecutionPolicy Bypass -File scripts/refresh-demo-data.ps1 -Restore
```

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

## Ekran görüntülerini yenileme

Görüntüler çalışan uygulamadan, ayrı bir örnek veritabanıyla alınır; `clinora` veritabanına dokunulmaz:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\capture-screenshots.ps1
```

## Diyagramları yenileme

Kaynaklar `docs/diagrams` içindeki `.mmd` dosyalarıdır. Değiştirdikten sonra resimleri yeniden çizdirin:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\render-diagrams.ps1
```
