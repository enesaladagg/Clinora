# [Agent-5] Final Denetim

Tarih: 7 Aralık 2026

## Doğrulananlar

| Kontrol | Yöntem | Sonuç |
|---|---|---|
| Derleme | Temiz derleme | 0 hata, 1 uyarı (`DX1000`, DevExpress değerlendirme bildirimi) |
| Birim ve entegrasyon testleri | Gerçek PostgreSQL üzerinde | 71/71 |
| Ekranlar | Gerçek formları açan geçici sınama programları | 64/64 kontrol |
| Migration ile model uyumu | `has-pending-model-changes` | Fark yok |
| Güvenlik açığı bulunan paket | `dotnet list package --vulnerable` | Yok |
| Standart WinForms kontrolü | Kaynak taraması | Yok |
| UI veya Business'ta `DbContext` | Kaynak taraması ve derleyici | Yok |
| `.Result` / `.Wait()` | Analyzer, derleme hatası | Yok |
| `TODO`, yarım metot | Kaynak taraması | Yok |
| SQL injection | Yalnızca LINQ ve parametreli sorgu | Ham SQL yalnızca migration'da, sabit metin |

## Faz 5 denetiminde bulunup düzeltilenler

| Bulgu | Etki | Düzeltme |
|---|---|---|
| Yükleme sürerken gelen istek yok sayılıyordu | AI geçmişinde bir hastanın adı altında diğerinin raporu kalabilirdi | İstek kuyruğa alınıyor, eski satırlar hemen temizleniyor |
| Seans planlarken kontrendikasyon kontrolü yoktu | Kalp pili olan hastaya TENS planlanabiliyordu | Kritik risk reddediliyor, yüksek risk gerekçe istiyor |
| Muayene penceresi sormadan kapanıyordu | Yazılan not kaybolabilirdi | Kaydedilmemiş değişiklik uyarısı |

## Güvenlik ve veri

- Parolalar PBKDF2-SHA256 ve kullanıcıya özel salt ile saklanır; 5 hatalı denemede geçici kilit.
- Yetki her service metodunda kontrol edilir; menü gizleme güvenlik sayılmaz.
- AI'a ad, kimlik no, telefon gönderilmez; serbest metindeki desenler maskelenir. Üçüncü kişilerin
  adları güvenilir biçimde ayıklanamaz, bu yüzden ücretsiz katmanlara yalnızca kurgusal veri gönderilmelidir.
- Depodaki parolalar yalnızca yerel geliştirme veritabanı ve kurgusal demo hesapları içindir. Gerçek bir
  kurulumda değiştirilmeleri gerekir.

## Bilinen sınırlar

- Gemini ve Groq istemcileri canlı API anahtarıyla denenmedi; sahte HTTP yanıtlarıyla test edildi.
- Çevrimdışı risk kuralları demo seviyesindedir, tıbbi olarak doğrulanmamıştır.
- Takvimde sürükle-bırak ve sağ tık menüsü otomatik sınanmadı.
- Designer dosyaları Visual Studio tasarım görünümünde açılarak doğrulanmadı.
- Diş ve eklem hareket açıklığı bulguları ekranda düzenlenemez (kayıttaki veri korunur).
- Kullanıcı kendi parolasını değiştiremez; yönetici yeniler.
- Dashboard tüm tedavi planlarını belleğe alır; büyük veri için sorgu tarafında toplulaştırma gerekir.
- DevExpress trial süresi sınırlıdır ve uygulama dağıtılamaz.
