# Jüri Sunum ve Demo Rehberi

Hedef 10 dakika: 2 dakika anlatım, 6 dakika demo, 1-2 dakika kod; kalan süre soruya kalsın.
Adımlar **zorunlu** ve *isteğe bağlı* olarak işaretlidir; süre daralırsa yalnızca zorunlular gösterilir.

## 1. Sunumdan önce

**Bir gün önce**
- [ ] DevExpress hesabından trial bitiş tarihini kontrol edin.
- [ ] `Clinora-Baslat.cmd` ile uygulamayı açıp `admin` ile giriş yapın.
- [ ] Randevu takvimi boş veya hep geçmişte görünüyorsa demo verisini yenileyin (aşağıda).
- [ ] Demoyu çevrimdışı motorla yapın: yanıt süresi öngörülebilir olur, internet gerekmez. Anahtarlar tanımlıysa
      uygulamayı onlarsız başlatmak için proje klasöründe PowerShell'de:
      `$env:Ai__Gemini__ApiKey=''; $env:Ai__Groq__ApiKey=''; .\Clinora-Baslat.cmd`
      Canlı yapay zekayı ayrıca göstermek isterseniz bir gün önce bir kez deneyin.
- [ ] Demo hesaplarının parolasını ezberleyin; jürinin önünde ayar dosyasını açmayın.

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

## 2. Açılış (2 dakika)

- **Problem:** Poliklinikte tek muayene ile çok seanslı tedavinin aynı sistemde izlenmesi, randevu
  çakışmaları ve ilaç/alerji hataları.
- **Mimari:** 4 katman (`UI → Business → DataAccess → Entities`). UI veri erişimini derleyemez.
- **Veri:** Normalize PostgreSQL tabloları, değişken klinik veriler `jsonb`.
- **AI:** Gemini → Groq → çevrimdışı kural motoru. Alerji ve kontrendikasyon kuralları her zaman çalışır;
  yapay zeka bu riski silemez veya düşüremez.

## 3. Demo senaryosu (6 dakika)

### A. Hasta kabul (`kabul`)
0. **Zorunlu.** Uygulama **Bugün** listesiyle açılır: bir hastayı seçip **Hasta Geldi** deyin, durumun renkli değiştiğini gösterin.
1. *İsteğe bağlı.* **Hastalar:** "Ayşe" arayın, satırı açıp randevu geçmişini gösterin. **Randevu Ver** düğmesi seçili hastayla randevu formunu açar.
2. **Zorunlu.** **Randevu Takvimi → Yeni Randevu:** Ayşe Yılmaz, Uzm. Dr. Selin Aydın, yarın bir saat. Kaydedin.
3. **Zorunlu.** Aynı saate ikinci randevu açmayı deneyin: kırmızı çakışma uyarısı çıkar. "Bunu veritabanı da engeller."
4. *İsteğe bağlı.* Menüde muayene ekranlarının **olmadığını** gösterin (rol bazlı yetki).

### B. Hekim muayenesi (`dr.aydin`)
1. **Zorunlu.** **Hastalar** → Ayşe Yılmaz → **Muayene Aç**. Üstteki kırmızı şeritte **Penisilin alerjisini** ve altındaki ön bakışı gösterin; AI anahtarı varsa birkaç saniye içinde "AI özeti" olarak yenilenir. Değerlendirme notuna birkaç cümle yazınca "Canlı öneri" şeridi belirir. (Takvimden açmak da mümkün: bugünkü bir randevuya sağ tık → **Muayeneyi aç** (ileri tarihli randevuda kapalıdır); sunumdan önce bir kez deneyin.)
2. *İsteğe bağlı.* **AI Copilot → Hasta Geçmişini Özetle:** muayeneden önce geçmiş, alerji ve bakılacaklar tek ekranda.
   Sonra nota `İki gündür boğaz ağrısı var, ateş yok. TA 120/80, nabız 84.` yazın →
   **Notu Ayrıştır** → **Sonucu Kayda Aktar**. "Ateş yok" ifadesinin şikâyete eklenmediğini ve aktarılan metnin "Yapay zeka önerisi" etiketiyle işaretlendiğini gösterin.
3. *İsteğe bağlı.* Tanı kodu `J02.9`, tanı `Akut farenjit` yazıp **Kaydet**.
4. **Zorunlu.** **Reçete → Yeni Reçete:** `Amoksisilin 500 mg` seçer seçmez kutuda *Kritik, penisilin alerjisi* uyarısı çıkar (**Risk Kontrolü** düğmesine basmak gerekmez). İsterseniz **AI İkinci Görüş** düğmesini gösterin.
   **Reçeteyi Yaz** deyince gerekçe sorulur; **vazgeçin**, `Parasetamol 500 mg` ile değiştirip yazın.
5. *İsteğe bağlı.* **Epikriz → Taslak Oluştur** → **PDF Kaydet**, ardından **Kaydet** ve **Tamamla**. Kayıt kilitlenir.
   Reçete sekmesindeki **PDF Kaydet** de kilitli kayıtta çalışır.
6. *İsteğe bağlı.* **AI Rapor Geçmişi:** Ayşe Yılmaz → hangi motorun yanıtladığı, yedek geçiş izi, **★ Hastam** işareti ve onay bekleyen raporlar.

### C. Seanslı tedavi (`dr.arslan`)
1. *İsteğe bağlı.* **Muayene ve Tedavi:** Ali Çelik'in planını açın. Süreç çubuğu, seans listesi ve ağrı grafiği.
2. **Zorunlu.** **Seans Planla:** işlem adına `TENS` yazın → *kalp pili* nedeniyle **reddedilir**.
3. `Egzersiz tedavisi` ile planlayın.

### D. Yönetim (`admin`)
1. *İsteğe bağlı.* **Özet Paneli:** doluluk, tamamlanma, katılım göstergeleri ve bölüm dağılımı.
2. *İsteğe bağlı.* **Hekimler → Yeni** ile hekim ekleyin, **Giriş Hesabı** açın.
3. *İsteğe bağlı.* **İşlem Geçmişi:** kimin ne zaman hangi kaydı açtığı veya değiştirdiği. Alan adı yazar, değeri yazmaz. Menüde **Muayene ve Tedavi** ile **AI Rapor Geçmişi**nin olmadığını da gösterin: yönetici tıbbi kayıtları göremez.
4. *İsteğe bağlı.* **Ayarlar** (soldaki Hesap grubu ya da başlık çubuğunda adınıza tıklayınca **Hesap Ayarları**): telefon ve e-postayı değiştirin, parola alanlarını gösterin. Ad ve rolün yalnızca yönetici tarafından değiştirildiğini söyleyin.

**Hesap değiştirmek zaman alır:** dört hesap yerine yalnızca `kabul` ve `dr.aydin` ile ilerleyin; C-2 için
`dr.arslan`'a geçmek gerekir, süre yoksa atlayın ve kalp pili kuralını sözle anlatın.

## 3a. Kod gösterimi (1-2 dakika)

Visual Studio'da önceden açık bekletin, her birinde 20-30 saniye:

1. `src/Clinora.Entities/Clinical/ClinicalRecord.cs`: soyut sınıf; `GetProcessSteps()` ve
   `GetProgressPercentage()` iki kayıt türünde farklı (çok biçimlilik), `Status` yalnızca kurallı geçişle değişir.
2. `src/Clinora.Entities/Clinical/States/ConcreteTreatmentStates.cs`: State deseni, her durum hangi geçişe izin verdiğini bilir.
3. `src/Clinora.Business/AI/Pipeline/AiFallbackChain.cs`: aynı arayüzü uygulayan üç sağlayıcı sırayla denenir (Strategy).
4. `src/Clinora.Business/AI/Pipeline/RiskMerger.cs`: yapay zeka kuralın bulduğu riski düşüremez.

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
| Hasta verisi AI'a gidiyor mu? | Ad, kimlik no, telefon ve adres alanları gitmez; yaş, cinsiyet, alerji, hastalık, ilaç ve maskelenmiş not gider. Serbest nottaki üçüncü kişi adları güvenle ayıklanamaz, bu yüzden yalnızca kurgusal veri kullanıyoruz. |
| Silinen kayıt ne olur? | Soft delete. Tıbbi kaydı olan hasta veya hekim hiç silinemez. |
| Nasıl test ettiniz? | 170 otomatik test: iş kuralları gerçek PostgreSQL üzerinde geçici veritabanıyla. Ekranlar ayrıca otomatik açılıp denendi. |
| Neden testlerde gerçek veritabanı? | Çakışma engeli, `jsonb` ve kısıtlar PostgreSQL'e özgü; sahte veritabanı bunları sınayamaz. |
| İki kişi aynı kaydı değiştirirse? | Her satırda sürüm (`xmin`) var; ikinci kayıt reddedilir, kullanıcı güncel veriyi görür. |
| Kim neyi değiştirdi, görülebiliyor mu? | Evet, **İşlem Geçmişi**: girişler, hasta ve klinik kayıtların açılması, ekleme, değişiklik ve silme. Tıbbi değerler günlüğe yazılmaz. |
| Bilgisayar başından kalkılırsa? | 10 dakika işlem yapılmazsa oturum kilitlenir; açık iş korunur, parola istenir. Süre `Security:IdleLockMinutes` ayarıdır. |
| Kritik riskte neden seans reddedilip reçete gerekçeyle yazılıyor? | Kalp pilinde elektroterapinin güvenli bir yolu yok. İlaçta ise hekim yarar-zarar kararı verebilir; bu yüzden gerekçe zorunlu ve kayıtta kalır. |
| Parolalar nasıl saklanıyor? | PBKDF2-SHA256, 600.000 tekrar ve kişiye özel tuz; eski özetler ilk girişte yenilenir. 5 hatalı denemede hesap 5 dakika kilitlenir ve yanıt, kullanıcı adının var olup olmadığını belli etmez. |
| Gerçek hasta verisiyle kullanılabilir mi? | Hayır. Veriler kurgusal; kurallar klinik olarak doğrulanmadı; kişisel veri mevzuatı için ek önlem gerekir. |
| Yapay zeka araçlarını kullandınız mı? | Evet, raporda belirtildiği gibi geliştirmede Claude Code kullanıldı. Sonuçlar testlerle ve ekranda denenerek doğrulandı. (Kendi katkınızı kendi cümlelerinizle anlatın.) |
| Neden WinForms ve DevExpress? | Ders DevExpress arayüzünü istiyor; masaüstü klinik ekranı için hazır takvim, grid ve rapor bileşenleri sağlıyor. |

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
