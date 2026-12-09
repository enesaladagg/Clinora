# Jüri Sunum ve Demo Rehberi

Toplam süre yaklaşık 12 dakika: 3 dakika anlatım, 8 dakika demo, kalanı soru.

## 1. Sunumdan önce

**Bir gün önce**
- [ ] DevExpress hesabından trial bitiş tarihini kontrol edin.
- [ ] `Clinora-Baslat.cmd` ile uygulamayı açıp `admin` ile giriş yapın.
- [ ] Randevu takvimi boş veya hep geçmişte görünüyorsa demo verisini yenileyin (aşağıda).
- [ ] İnternet olmayacaksa sorun yok: AI çevrimdışı motorla çalışır.

**Sunumdan 10 dakika önce**
- [ ] Docker Desktop açık.
- [ ] Uygulama giriş ekranında bekliyor.
- [ ] Ekran ölçeği ve projeksiyon çözünürlüğü denenmiş.

**Demo verisini yenilemek** (dikkat: girdiğiniz tüm kayıtlar silinir)

Seed tarihleri ilk kurulum gününe göre üretilir. Proje klasöründe:

```powershell
docker compose down -v
```

Ardından `Clinora-Baslat.cmd` dosyasını çalıştırın.

**Hesaplar:** `admin`, `kabul`, `dr.aydin` (Dahiliye), `dr.sahin` (Kardiyoloji), `dr.arslan` (Fizik Tedavi).
Ortak parola, kurulumda belirlediğiniz demo parolasıdır (`src/Clinora.UI/appsettings.Local.json`).

## 2. Açılış (3 dakika)

- **Problem:** Poliklinikte tek muayene ile çok seanslı tedavinin aynı sistemde izlenmesi, randevu
  çakışmaları ve ilaç/alerji hataları.
- **Mimari:** 4 katman (`UI → Business → DataAccess → Entities`). UI veri erişimini derleyemez.
- **Veri:** Normalize PostgreSQL tabloları, değişken klinik veriler `jsonb`.
- **AI:** Gemini → Groq → çevrimdışı kural motoru. Alerji ve kontrendikasyon kuralları her zaman çalışır;
  yapay zeka bu riski silemez veya düşüremez.

## 3. Demo senaryosu (8 dakika)

### A. Hasta kabul (`kabul`)
0. Uygulama **Bugün** listesiyle açılır: bir hastayı seçip **Hasta Geldi** deyin, durumun renkli değiştiğini gösterin.
1. **Hastalar:** "Ayşe" arayın, satırı açıp randevu geçmişini gösterin. **Randevu Ver** düğmesi seçili hastayla randevu formunu açar.
2. **Randevu Takvimi → Yeni Randevu:** Ayşe Yılmaz, Uzm. Dr. Selin Aydın, yarın bir saat. Kaydedin.
3. Aynı saate ikinci randevu açmayı deneyin: kırmızı çakışma uyarısı çıkar. "Bunu veritabanı da engeller."
4. Menüde muayene ekranlarının **olmadığını** gösterin (rol bazlı yetki).

### B. Hekim muayenesi (`dr.aydin`)
1. Takvimde az önceki randevuya sağ tıklayın → **Muayeneyi aç**. Üstteki kırmızı şeritte **Penisilin alerjisini** gösterin. (Randevusuz hasta için: Hastalar → **Muayene Aç**.)
2. **AI Copilot → Hasta Geçmişini Özetle:** muayeneden önce geçmiş, alerji ve bakılacaklar tek ekranda.
   Sonra nota `İki gündür boğaz ağrısı var, ateş yok. TA 120/80, nabız 84.` yazın →
   **Notu Ayrıştır** → **Sonucu Kayda Aktar**. "Ateş yok" ifadesinin şikâyete eklenmediğini gösterin.
3. Tanı kodu `J02.9`, tanı `Akut farenjit` yazıp **Kaydet**.
4. **Reçete → Yeni Reçete:** `Amoksisilin 500 mg` seçer seçmez kutuda *Kritik, penisilin alerjisi* uyarısı çıkar (**Risk Kontrolü** düğmesine basmak gerekmez). İsterseniz **AI İkinci Görüş** düğmesini gösterin.
   **Reçeteyi Yaz** deyince gerekçe sorulur; **vazgeçin**, `Parasetamol 500 mg` ile değiştirip yazın.
5. **Epikriz → Taslak Oluştur** → **PDF Kaydet**, ardından **Kaydet** ve **Tamamla**. Kayıt kilitlenir.
   Reçete sekmesindeki **PDF Kaydet** de kilitli kayıtta çalışır.

### C. Seanslı tedavi (`dr.arslan`)
1. **Muayene ve Tedavi:** Ali Çelik'in planını açın. Süreç çubuğu, seans listesi ve ağrı grafiği.
2. **Seans Planla:** işlem adına `TENS` yazın → *kalp pili* nedeniyle **reddedilir**.
3. `Egzersiz tedavisi` ile planlayın.

### D. Yönetim (`admin`)
1. **Özet Paneli:** doluluk, tamamlanma, katılım göstergeleri ve bölüm dağılımı.
2. **Hekimler → Yeni** ile hekim ekleyin, **Giriş Hesabı** açın.
3. **AI Rapor Geçmişi:** Ayşe Yılmaz → hangi motorun yanıtladığı ve yedek geçiş izi. Doktor hesabıyla listede **★ Hastam** işaretini ve onay bekleyen raporları (özet panelindeki düğme) gösterin.

4. **Ayarlar** (menüde Hesap grubu): telefon ve e-postayı değiştirin, parola alanlarını gösterin. Ad ve rolün yalnızca yönetici tarafından değiştirildiğini söyleyin.

**Süre kısalırsa:** B-4 (alerji uyarısı) ve C-2 (kalp pili) mutlaka gösterilsin.

## 4. Olası sorular

| Soru | Kısa cevap |
|---|---|
| OOP nerede? | `Person` → Hekim/Hasta/Personel; `ClinicalRecord` → muayene/tedavi planı. Süreç çubuğu tipe bakmadan `GetProcessSteps()` çağırır (polymorphism). |
| State Pattern neden? | Geçersiz geçişler dağınık `switch` yerine ilgili state sınıfında reddedilir. |
| EF zaten repository değil mi? | Evet; ek soyutlama katman ayrımını görünür kılar ve `IQueryable` sızmasını önler. Bunun bir maliyeti olduğunu kabul ediyoruz. |
| Neden hem tablo hem `jsonb`? | İlişkisel ve sorgulanan veri tabloda; branşa göre şekli değişen bulgular ve AI çıktıları `jsonb`'de. |
| Neden owned type değil? | EF Core 10 JSON eşlemesi için complex type + `ToJson()` öneriyor. |
| Çift randevu nasıl engelleniyor? | Uygulama anlamlı mesaj verir; PostgreSQL exclusion constraint eşzamanlı iki kaydı da engeller. |
| İnternet yoksa? | Çevrimdışı kural motoru; durum çubuğunda "Çevrimdışı Demo Motoru Aktif" yazar. |
| AI yanlış söylerse? | Çıktı şemaya göre doğrulanır, hekim onayı olmadan kayda yazılmaz, güvenlik kuralları ayrıca çalışır. |
| Hasta verisi AI'a gidiyor mu? | Kimlik bilgisi gitmez; yaş, cinsiyet, alerji, hastalık, ilaç ve maskelenmiş not gider. |
| Silinen kayıt ne olur? | Soft delete. Tıbbi kaydı olan hasta veya hekim hiç silinemez. |
| Nasıl test ettiniz? | 79 test, gerçek PostgreSQL üzerinde. |

## 5. Dürüstçe söylenecek sınırlar

Sorulmadan da bir cümleyle belirtmek güven verir:
- Ücretsiz AI katmanları yoğunlukta yanıt vermeyebilir; zincir diğer motora geçer. Sunumdan önce bir kez deneyin.
- Risk kuralları örnek niteliğindedir, klinik kullanım için doğrulanmamıştır.
- DevExpress değerlendirme sürümüyle geliştirildi.

Ayrıntılı liste: [Final-Denetim.md](Final-Denetim.md).

## 6. Bir şey ters giderse

| Belirti | Yapılacak |
|---|---|
| "Veritabanına bağlanılamadı" | Docker Desktop'ı açın, **Tekrar Dene** |
| AI yanıtı gecikiyor | **İsteği İptal Et**; anahtarsız çalışmak için `Ai__Gemini__ApiKey` ve `Ai__Groq__ApiKey` değişkenlerini kaldırın |
| Hesap kilitlendi | 5 dakika bekleyin veya `admin` ile parolayı yenileyin |
| Beklenmeyen hata | Hata kodunu not edin; log `%LOCALAPPDATA%\Clinora\logs` |
