# Clinora Kurulum Rehberi

Clinora iki yolla çalıştırılır:

| Yol | Kime uygun | Gerekenler |
|---|---|---|
| **A. Setup ile kurulum** | Uygulamayı yalnızca kullanacak olanlar | Windows 10/11 (64 bit), Docker Desktop |
| **B. Kaynak koddan çalıştırma** | Kodu inceleyecek veya geliştirecek olanlar | Yukarıdakiler ve .NET 10 SDK |

İki yolda da veritabanı (PostgreSQL 17) Docker içinde çalışır; ayrıca bir veritabanı programı kurulmaz.

## Kurmadan önce

1. [Docker Desktop](https://www.docker.com/products/docker-desktop/) kurulu olmalı. Kurduktan sonra bir kez açıp
   alt köşede "Engine running" yazdığını görün.
2. İlk açılışta internet bağlantısı olmalı; Docker, PostgreSQL imajını bir kez indirir.

## A. Setup ile kurulum

`Clinora-Setup-1.2.exe` dosyasını çift tıklayın. Kurulum yalnızca sizin kullanıcı hesabınıza yapılır,
yönetici izni istemez ve .NET gerektirmez.

Dosya imzasız olduğu için Windows "bilgisayarınızı korudu" uyarısı verebilir. Dosyayı kendiniz ürettiyseniz
**Ek bilgi → Yine de çalıştır** ile devam edin; kaynağını bilmediğiniz bir kopyayı çalıştırmayın.

### 1. Bilgiler
Gereksinimleri okuyup **Sonraki** düğmesine tıklayın.

![Bilgiler sayfası](kurulum/01-bilgiler.png)

### 2. Konum
Önerilen klasörü değiştirmeniz gerekmez.

![Kurulum konumu](kurulum/02-konum.png)

### 3. Kısayol
Başlat menüsü kısayolu her zaman eklenir. Masaüstünde de istiyorsanız kutuyu işaretleyin.

![Kısayol seçimi](kurulum/03-kisayol.png)

### 4. Demo parolası
Örnek hesapların parolasını siz belirlersiniz: en az 8 karakter, en az bir harf ve bir rakam.
Bu parolayı unutmayın; giriş ekranında gerekecek. Veritabanının parolası ayrıca rastgele üretilir.

![Demo parolası](kurulum/04-demo-parolasi.png)

### 5. Kurulum
Özeti kontrol edip **Kur** düğmesine tıklayın.

![Kurulmaya hazır](kurulum/05-hazir.png)

### 6. Bitiş
**Clinora'yı şimdi aç** işaretliyken **Bitti** düğmesine tıklayın. Küçük bir siyah pencere Docker'ı ve veritabanını
hazırlar, sonra kendiliğinden kapanır. İlk açılış birkaç dakika sürebilir.

![Kurulum tamamlandı](kurulum/06-kuruldu.png)

### 7. Giriş

![Giriş ekranı](kurulum/07-giris.png)

| Kullanıcı adı | Rol |
|---|---|
| `admin` | Yönetici |
| `kabul`, `kabul2` | Hasta Kabul |
| `dr.aydin`, `dr.sahin`, `dr.arslan` | Hekim |

Hepsinin parolası 4. adımda belirlediğiniz demo parolasıdır.

## B. Kaynak koddan çalıştırma

```powershell
git clone https://github.com/enesaladagg/Clinora.git
```

Klasördeki `Clinora-Baslat.cmd` dosyasını çift tıklayın. İlk çalıştırmada demo parolasını sorar; sonra Docker'ı,
veritabanını ve uygulamayı sırayla açar. Ayrıntılar [README](../README.md) dosyasındadır.

Setup ile kurulan sürüm ve kaynak koddan çalışan sürüm **ayrı veritabanları** kullanır. Aynı bilgisayarda birlikte
durabilirler, ama birinde eklenen hasta diğerinde görünmez.

## Yapay zekâ anahtarları (isteğe bağlı)

Anahtar yoksa çevrimdışı kural motoru çalışır. Anahtarlarınız varsa Windows'ta kullanıcı ortam değişkeni olarak
tanımlayıp uygulamayı yeniden açın: `Ai__Gemini__ApiKey` ve `Ai__Groq__ApiKey`. Anahtarları dosyaya yazmayın.

## Kaldırma

**Ayarlar → Uygulamalar → Yüklü uygulamalar → Clinora → Kaldır.** Kaldırırken Docker Desktop açık olsun.

![Kaldırma sorusu](kurulum/08-kaldirma.png)

- **Hayır** (varsayılan): kayıtlar korunur; Clinora yeniden kurulunca aynı kayıtlarla açılır.
- **Evet:** veritabanı kalıcı olarak silinir, geri alınamaz.

Veritabanı o an silinemezse kaldırıcı bunu söyler ve parolaları korur.

## Sorun giderme

| Belirti | Çözüm |
|---|---|
| "Docker Desktop açılamadı" | Docker Desktop'ı elle açın, hazır olmasını bekleyip kısayolu yeniden çalıştırın |
| "Veritabanına ulaşılamıyor" | Docker Desktop'ın açık olduğunu kontrol edip açılış ekranında **Yeniden Dene** düğmesine tıklayın |
| 5432 portu dolu | Bir şey yapmanız gerekmez; setup ile kurulan sürüm boş bir porta geçer |
| Parola 5 kez yanlış girildi | Hesap 5 dakika kilitlenir; bekleyip yeniden deneyin |
| Beklenmeyen hata kodu | Günlük dosyaları `%LOCALAPPDATA%\Clinora\logs` klasöründedir |

## Setup dosyasını yeniden üretme

Gerekenler: .NET 10 SDK ve [Inno Setup 6](https://jrsoftware.org/isinfo.php).

```powershell
winget install JRSoftware.InnoSetup
```

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\build-installer.ps1
```

Dosya `installer\cikti` klasöründe oluşur. DevExpress değerlendirme sürümünü içerdiği için Git'e eklenmez ve
dağıtılmaz.
