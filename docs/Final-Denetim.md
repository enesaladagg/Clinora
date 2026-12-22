# Final Denetim

İlk denetim: 7 Aralık 2026. Son güncelleme: 22 Aralık 2026.

## Doğrulananlar

| Kontrol | Yöntem | Sonuç |
|---|---|---|
| Derleme | Temiz derleme | 0 hata, 1 uyarı (`DX1000`, DevExpress değerlendirme bildirimi) |
| Birim ve entegrasyon testleri | İş kuralları gerçek PostgreSQL üzerinde; PDF ve kabuk ayrı projede | 161/161 |
| Ekranlar | Gerçek formları açan geçici sınama programları | 175/175 kontrol |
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
| Aynı uyarı dokunulmamış kayıtta da çıkıyordu | Gereksiz soru, uyarıya güven azalırdı | Epikriz editörünün gecikmeli olayı yerine `Modified` bayrağı |

## Güvenlik ve veri

- Parolalar PBKDF2-SHA256 (600.000 tekrar) ve kullanıcıya özel salt ile saklanır; 5 hatalı denemede geçici kilit. Giriş reddi, kullanıcı adının var olup olmadığını belli etmez.
- Yönetici tıbbi kayıtları ve AI raporlarını göremez; hasta kartında alerji ve ilaç bilgisi boş gelir, kaydetmek bunları değiştirmez.
- **İşlem Geçmişi** girişleri, kayıt görüntülemeyi ve değişiklikleri tutar; değişen alanın adı yazılır, değeri yazılmaz. Günlüğü veritabanına doğrudan erişen biri değiştirebilir.
- 10 dakika boşta kalan oturum kilitlenir.
- Yetki her service metodunda kontrol edilir; menü gizleme güvenlik sayılmaz.
- AI'a ad, kimlik no, telefon gönderilmez; serbest metindeki desenler maskelenir. Üçüncü kişilerin
  adları güvenilir biçimde ayıklanamaz, bu yüzden ücretsiz katmanlara yalnızca kurgusal veri gönderilmelidir.
- Depoda parola veya bağlantı dizesi yoktur; `Kurulum.ps1` bunları izlenmeyen yerel dosyalara yazar. Gerçek bir
  kurulumda değiştirilmeleri gerekir.

## Bilinen sınırlar

- Gemini ve Groq canlı anahtarla kurgusal veriyle sınandı (7 Aralık 2026). `gemini-3.8-flash` o gün "yoğun talep" (HTTP 503) döndürdü, Groq devraldı; Gemini isteği `gemini-3.5-flash-lite` ile doğrulandı.
- `gemini-3.8-flash` yanıt vermeden önce düşündüğü için 13-26 saniye sürüyor. 15 saniyelik sınırda isteklerin çoğu Groq'a düşüyordu; 13 Aralık'ta Gemini sınırı 30 saniyeye çıkarıldı, Groq 15 saniyede kaldı. Zaman aşımına uğrayan motor 60 saniye atlanır.
- Çevrimdışı risk kuralları demo seviyesindedir, tıbbi olarak doğrulanmamıştır.
- Takvimde sürükle-bırak ve sağ tık menüsü otomatik sınanmadı.
- Designer dosyaları Visual Studio tasarım görünümünde açılarak doğrulanmadı.
- Diş ve eklem hareket açıklığı bulguları ekranda düzenlenemez (kayıttaki veri korunur).
- Reçete PDF çıktısı örnektir, resmî e-reçete değildir; DevExpress trial ile üretilen PDF'lerde değerlendirme sürümü yazısı çıkar.
- Boşta kilit yalnızca bu uygulamadaki klavye ve fare kullanımına bakar.
- Dashboard tüm tedavi planlarını belleğe alır; büyük veri için sorgu tarafında toplulaştırma gerekir.
- DevExpress trial süresi sınırlıdır ve uygulama dağıtılamaz.
