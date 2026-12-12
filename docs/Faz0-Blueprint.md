# Faz 0: Mimari Blueprint

**Proje:** Klinik Yönetimi, Tedavi Süreci Takibi ve Yapay Zeka Destek Otomasyonu
**Tarih:** 7 Aralık 2026
**Durum:** Tarihsel tasarım belgesi. Projenin başında hazırlandı; uygulama tamamlandı. Güncel durum için `README.md` ve `docs/Final-Denetim.md` dosyalarına bakın. Aşağıdaki "henüz yok" ve "yapılacak" notları o günü anlatır.

---

## 0. Başlangıçta alınan kararlar

Başlangıç şartnamesindeki bazı maddelerin bugün geçerli olmadığı ya da daha doğru bir karşılığı olduğu görüldü; aşağıdaki karşılıklar seçildi.

| # | Şartnamedeki | Seçilen | Gerekçe |
|---|---|---|---|
| K1 | `net8.0-windows` veya `net10.0-windows` | **`net10.0-windows`** | .NET 8 desteği 10 Kasım 2026'da bitti. DevExpress v26.2 de en az .NET 10 istiyor. Makinede SDK 10.0.402 kurulu. |
| K2 | Groq `llama-3.3-70b-versatile` | **`openai/gpt-oss-120b`** | Eski model 16 Ağustos 2026'da free ve developer tier için kapatıldı. Yeni model production listesinde ve `json_schema` strict mode destekliyor. |
| K3 | Owned JSON mapping (`.ToJson()`) | **Complex type + `.ToJson()`** | EF Core 10 / Npgsql 10 için önerilen yol bu; owned entity ile JSON mapping artık önerilmiyor. Sonuç yine native `jsonb`. |
| K4 | Gemini `response_mime_type` | **Interactions API**, `response_format.mime_type` | Model aynı (`gemini-3.8-flash`). `generateContent` hâlâ destekleniyor ama "legacy"; yeni projeler için Interactions API öneriliyor. |
| K5 | 8 core tablo | **+8 yardımcı tablo** | Login, çalışma saatleri ve Risk Guard (alerji, kronik hastalık, ilaç kataloğu) bunlar olmadan yapılamaz. |
| K6 | Risk Guard AI zincirinde | **Deterministik kurallar her zaman çalışır**, AI yalnızca ekler | Hasta güvenliği LLM'in doğru cevap vermesine bağlı kalmamalı. AI, kural motorunun bulduğu riski silemez ya da düşüremez. |
| K7 | Strict 4-layer | 4 layer + **`Clinora.Tests`** (xUnit) | Ayrı bir layer değil. Çakışma motoru, State Pattern ve offline kurallar jüriye testle kanıtlanır. |
| K8 | HTTP 429/5xx/timeout'ta fallback | Ek olarak **401/403/404, network ve schema hatasında** da fallback | K2'deki gibi bir model kapatması 404 döndürür; demo bu yüzden durmamalı. |

**Ön koşul:** Makinede DevExpress kurulu değil. Faz 1 ve 2 için gerekmiyor. **Faz 3 başlamadan** lisans anahtarı veya trial ile NuGet erişimi gerekecek. Trial 30 günlük olduğu için erken başlatmayın; teslim ve sunum tarihine göre zamanlayın. O gün yayında olan en güncel stable v26.x sürümü sabitlenecek.

Docker 29.8.2 ve Visual Studio Community 2026 (18.11) makinede mevcut.

---

## 1. Solution & Folder Tree

```text
Clinora/
├── Clinora.slnx
├── Directory.Build.props          # Nullable, ImplicitUsings, TreatWarningsAsErrors
├── Directory.Packages.props       # Central Package Management
├── global.json                    # SDK 10.0.x
├── docker-compose.yml             # postgres:17 + pgAdmin (profile: tools)
├── .env.example                   # DB parolası şablonu (.env commit edilmez)
├── .editorconfig
├── .gitignore
├── README.md
├── docs/
│   ├── Faz0-Blueprint.md
│   └── Juri-Sunum-Rehberi.md      # Faz 5
├── src/
│   ├── Clinora.Entities/         # net10.0, hiçbir projeye bağımlı değil
│   │   ├── Common/                # BaseEntity, Person, ISoftDeletable
│   │   ├── People/                # Patient, Doctor, ClinicStaff, UserAccount
│   │   ├── Organization/          # Department, DoctorWorkingHour
│   │   ├── Medical/               # PatientAllergy, PatientChronicCondition,
│   │   │                          # PatientMedication, Medication
│   │   ├── Scheduling/            # Appointment
│   │   ├── Clinical/              # ClinicalRecord, OutpatientConsultation,
│   │   │                          # MultiSessionTherapyPlan, TreatmentSession,
│   │   │                          # Prescription, PrescriptionItem
│   │   │   └── States/            # ITreatmentState ve concrete state'ler
│   │   ├── Json/                  # ExaminationFindings, AI report payload'ları
│   │   ├── Enums/
│   │   └── Exceptions/            # DomainException, InvalidStateTransitionException
│   ├── Clinora.DataAccess/       # net10.0 → Entities
│   │   ├── Context/               # ClinicDbContext, DesignTimeDbContextFactory
│   │   ├── Configurations/        # IEntityTypeConfiguration<T>, her entity için bir dosya
│   │   ├── Interceptors/          # AuditAndSoftDeleteInterceptor
│   │   ├── Repositories/          # IRepository<T>, EfRepository<T>, özel repository'ler
│   │   ├── UnitOfWork/            # IUnitOfWork, IUnitOfWorkFactory
│   │   ├── Migrations/
│   │   ├── Seed/                  # ClinicDataSeeder
│   │   └── DependencyInjection.cs
│   ├── Clinora.Business/         # net10.0 → DataAccess, Entities
│   │   ├── Abstractions/          # I*Service, ICurrentUser, IClock
│   │   ├── Services/
│   │   ├── Scheduling/            # AppointmentConflictDetector
│   │   ├── Validation/            # FluentValidation validators (Türkçe mesaj)
│   │   ├── Dtos/
│   │   ├── Security/              # PasswordHasher, AuthorizationPolicy
│   │   ├── AI/
│   │   │   ├── Contracts/         # request/result record'ları
│   │   │   ├── Providers/         # Gemini, Groq, OfflineClinicalFallback
│   │   │   ├── Pipeline/          # AiFallbackChain, ProviderHealthTracker
│   │   │   ├── Safety/            # PatientDataMinimizer, AiResponseValidator
│   │   │   ├── Prompts/           # sistem prompt'ları (embedded resource)
│   │   │   └── Rules/             # offline kural dosyaları (embedded JSON)
│   │   ├── Common/                # OperationResult<T>
│   │   └── DependencyInjection.cs
│   └── Clinora.UI/               # net10.0-windows → Business, Entities
│       ├── Program.cs
│       ├── appsettings.json
│       ├── Bootstrap/             # ServiceRegistration, SplashForm, GlobalExceptionHandler
│       ├── Common/                # BaseModuleControl, INavigationService, IDialogService
│       ├── Shell/                 # LoginForm, MainForm
│       ├── Modules/
│       │   ├── Dashboard/
│       │   ├── Patients/
│       │   ├── Staff/             # doktor, bölüm, personel
│       │   ├── Scheduling/
│       │   ├── Treatments/
│       │   └── AiCopilot/
│       └── Resources/             # SVG ikonlar, epikriz şablonu
└── tests/
    └── Clinora.Tests/            # K7
```

### Bağımlılık kuralı

`UI → Business → DataAccess → Entities`

- UI, `ClinicDbContext` veya repository tipi **kullanmaz**. `Business`, DataAccess referansını `PrivateAssets="compile"` ile verir; ihlal derleme hatası olur.
- Migration ve seed işlemini Business'taki `IDatabaseInitializer` üzerinden UI tetikler.
- Entities içinde EF Core, DevExpress veya HTTP bağımlılığı bulunmaz.

### DI ve lifetime planı

| Bileşen | Lifetime | Not |
|---|---|---|
| `IDbContextFactory<ClinicDbContext>` | Singleton | Context, form ömrü boyunca **yaşamaz** |
| `IUnitOfWorkFactory` | Singleton | Her use-case: oluştur, kullan, dispose et |
| Business service'ler, validator'lar | Transient | State tutmaz |
| `ICurrentUser` (session) | Singleton | Desktop uygulamada tek kullanıcı |
| AI provider'ları | Transient, typed `HttpClient` | `IHttpClientFactory` ile |
| `ProviderHealthTracker` | Singleton | 429 sonrası bekleme süresi |
| Form ve module control'ler | Transient | Her document kendi `IServiceScope`'u ile açılır, kapanınca dispose edilir |

### Startup akışı

`async Task Main` **kullanılmayacak**: ilk `await` sonrasında devam kodu MTA thread'e geçer ve WinForms (clipboard, drag & drop, dialog'lar) bozulur.

1. `[STAThread] static void Main`: DPI `PerMonitorV2`, WXI skin, `tr-TR` culture.
2. `GlobalExceptionHandler` bağlanır.
3. Configuration ve DI container kurulur (`ValidateOnBuild`, `ValidateScopes`).
4. `SplashForm` açılır; `Shown` event'inde `await initializer.InitializeAsync(ct)` (içinde `MigrateAsync` + boşsa seed).
5. DB'ye ulaşılamazsa Türkçe `XtraMessageBox`: "Tekrar Dene / Çıkış".
6. `LoginForm`, ardından `MainForm`.

### GlobalExceptionHandler

Kaynaklar: `Application.ThreadException`, `AppDomain.UnhandledException`, `TaskScheduler.UnobservedTaskException`.

| Exception | Kullanıcıya | Log |
|---|---|---|
| `ValidationException` | Alan bazlı uyarı (`DXErrorProvider`) | Yok |
| `DomainException` | İş kuralı mesajı | Warning |
| `DbUpdateConcurrencyException` | "Kayıt başka bir işlemle değişti, yenileyin" | Warning |
| `PostgresException` 23505 / 23P01 | "Kayıt zaten var" / "Randevu çakışıyor" | Warning |
| `OperationCanceledException` | Sessiz | Debug |
| Diğer | Genel mesaj + hata kodu; stack trace gösterilmez | Error (dosyaya) |

---

## 2. OOP Hiyerarşisi ve Design Pattern Matrisi

### Class hiyerarşisi

```text
BaseEntity (abstract)
│  Id, CreatedAt/By, UpdatedAt/By, IsDeleted, DeletedAt/By
├── Person (abstract)  ── FirstName, LastName, NationalId, BirthDate, Gender, Phone, Email
│   │                     + abstract RoleTitle, + virtual DisplayName
│   ├── Patient        ── "Ayşe Yılmaz (H-2026-00042)"
│   ├── Doctor         ── "Uzm. Dr. Mehmet Demir"
│   └── ClinicStaff    ── "Zeynep Kaya (Hasta Kabul)"
├── ClinicalRecord (abstract)
│   │  + abstract RecordTypeName, GetProgressPercentage(),
│   │    GetProcessSteps(), EnsureCanComplete()
│   ├── OutpatientConsultation
│   └── MultiSessionTherapyPlan
├── Department, Appointment, TreatmentSession, Prescription, PrescriptionItem
└── PatientAllergy, PatientChronicCondition, PatientMedication,
    Medication, DoctorWorkingHour, UserAccount, AiAnalysisReport
```

### OOP ilkeleri

| İlke | Projedeki somut karşılığı |
|---|---|
| Inheritance | `BaseEntity → Person → Doctor`; `BaseEntity → ClinicalRecord → MultiSessionTherapyPlan` |
| Polymorphism | `StepProgressBar`, `record.GetProcessSteps()` sonucunu çizer. Tip kontrolü (`if is`) yapılmaz: muayene 3 adım, 10 seanslık tedavi 10 adım döner. |
| Encapsulation | `Status` private setter; yalnızca davranış metotlarıyla değişir. Koleksiyonlar `IReadOnlyCollection<T>`; ekleme `plan.ScheduleSession(...)` ile. |
| Abstraction | `IAiProvider`, `IUnitOfWork`, `ITreatmentState`, `IClock` |

### Mapping stratejisi

- **`Person` tablo değildir.** Yalnızca C# inheritance; `patients`, `doctors`, `clinic_staff` ayrı tablolardır. Tek "persons" tablosu gereksiz join ve nullable kolon üretirdi.
- **`ClinicalRecord` TPH'dir.** Tek `treatments` tablosu, `record_type` discriminator. `treatment_sessions` ve `prescriptions` tek FK hedefine bağlanır, ortak listeleme union gerektirmez. Alt tipe özel kolonlar `CHECK` constraint ile korunur.

### Design pattern matrisi

| Pattern | Nerede | Çözdüğü problem |
|---|---|---|
| Repository | `IRepository<T>` + `IPatientRepository`, `IAppointmentRepository` | Query'lerin tek yerde toplanması. `IQueryable` dışarı **sızdırılmaz**. |
| Unit of Work | `IUnitOfWork` | Randevu tamamlama + muayene açma gibi işlemler tek ACID transaction |
| Factory | `IUnitOfWorkFactory` | WinForms'ta uzun ömürlü `DbContext` sızıntısını önler |
| Strategy | `IAiProvider` (Gemini, Groq, Offline) | Provider değişimi service kodunu etkilemez |
| Chain of Fallback | `AiFallbackChain` | Sıralı deneme; son halka (Offline) hata vermez |
| State | `ITreatmentState` | Geçersiz geçişler `switch` yığını yerine state sınıfında reddedilir |
| Observer | .NET events, `ICriticalRiskNotifier` | `AlertControl`, business katmanını tanımadan tetiklenir |
| Interceptor | `SaveChangesInterceptor` | Audit alanları ve soft delete tek noktada |

> Generic Repository, EF Core üzerinde ikinci bir soyutlamadır ve jüri bunu sorabilir. Savunma: ders gereği N-Tier ayrımını görünür kılar, Business katmanını EF API'sinden ayırır ve test edilebilirlik sağlar.

### State Pattern: tedavi yaşam döngüsü

State sınıfları `Entities/Clinical/States` altındadır; kural, korunan veriyle aynı yerde durur. Business service yalnızca orkestrasyon yapar. DB'de yalnızca `status` enum'u saklanır.

```text
 Planned ──Start──▶ InProgress ──Complete──▶ Completed
    │                 │    ▲
    │             Suspend  Resume
    │                 ▼    │
    │               Suspended
    └──Cancel──▶ Cancelled ◀──Cancel── (InProgress, Suspended)
```

| Kural | OutpatientConsultation | MultiSessionTherapyPlan |
|---|---|---|
| `Suspend` | İzin yok | İzinli, gerekçe zorunlu |
| `Complete` | Tanı kodu ve muayene bulgusu zorunlu | Planlanan seansların tamamı `Completed` ya da gerekçeyle `Cancelled` |
| `Completed` / `Cancelled` sonrası | Kayıt salt okunur | Kayıt salt okunur |

**Randevu:** `Scheduled → Confirmed → CheckedIn → Completed`; `Cancelled` ve `NoShow` terminal.
**Seans:** `Planned → Completed | Missed | Cancelled`.
Bu iki basit akış için State sınıfı yerine geçiş tablosu kullanılır (over-engineering yok).

---

## 3. PostgreSQL Hibrit Şema

### Konvansiyonlar

- İsimlendirme `snake_case`. PK: `id uuid` (UUIDv7, zaman sıralı).
- Tüm tablolarda audit kolonları (aşağıdaki tablolarda tekrar edilmez):
  `created_at timestamptz NOT NULL`, `created_by uuid`, `updated_at timestamptz`, `updated_by uuid`, `is_deleted boolean NOT NULL DEFAULT false`, `deleted_at timestamptz`, `deleted_by uuid`.
- Concurrency token: PostgreSQL `xmin`.
- Zaman: DB'de **UTC** `timestamptz`; UI'da `Europe/Istanbul`.
- Enum'lar `varchar(30)` + `CHECK` (DB okunabilir kalır).
- Tüm FK'ler `ON DELETE RESTRICT`; silme işlemi soft delete'tir.

### ERD

```mermaid
erDiagram
    departments ||--o{ doctors : employs
    departments ||--o{ treatments : hosts
    doctors ||--o{ doctor_working_hours : has
    doctors ||--o{ appointments : takes
    doctors ||--o{ treatments : manages
    doctors |o--o| user_accounts : logs_in
    clinic_staff |o--o| user_accounts : logs_in
    patients ||--o{ patient_allergies : has
    patients ||--o{ patient_chronic_conditions : has
    patients ||--o{ patient_medications : uses
    patients ||--o{ appointments : books
    patients ||--o{ treatments : receives
    medications |o--o{ patient_medications : catalog
    medications ||--o{ prescription_items : prescribed
    appointments |o--o| treatments : originates
    treatments ||--o{ treatment_sessions : includes
    appointments |o--o| treatment_sessions : schedules
    treatments ||--o{ prescriptions : issues
    prescriptions ||--|{ prescription_items : contains
    patients ||--o{ ai_analysis_reports : subject
    treatments |o--o{ ai_analysis_reports : context
```

### Tablolar

**departments**

| Kolon | Tip | Kısıt |
|---|---|---|
| code | varchar(10) | NOT NULL, unique |
| name | varchar(100) | NOT NULL, unique |
| supports_multi_session | boolean | NOT NULL |
| default_appointment_minutes | integer | CHECK 5–240 |
| color_argb | integer | Scheduler rengi |

**doctors** (Person kolonları: `first_name varchar(60)`, `last_name varchar(60)`, `national_id char(11)`, `birth_date date`, `gender varchar(30)`, `phone varchar(20)`, `email varchar(120)`, `search_name varchar(130)`)

| Kolon | Tip | Kısıt |
|---|---|---|
| department_id | uuid | FK departments, NOT NULL, index |
| title | varchar(30) | NOT NULL |
| diploma_number | varchar(30) | NOT NULL, unique |

**clinic_staff** (Person kolonları +)

| Kolon | Tip | Kısıt |
|---|---|---|
| position | varchar(30) | NOT NULL |
| hire_date | date | NOT NULL |

**patients** (Person kolonları +)

| Kolon | Tip | Kısıt |
|---|---|---|
| protocol_number | varchar(20) | NOT NULL, unique, DB sequence ile |
| blood_type | varchar(30) | |
| has_pacemaker | boolean | NOT NULL, fizik tedavi kontrendikasyonu |
| address | varchar(300) | |
| emergency_contact_name / phone | varchar(120) / varchar(20) | |

**patient_allergies**: `patient_id` FK, `allergen_code varchar(40)`, `allergen_name varchar(100)`, `reaction varchar(200)`, `severity varchar(30)`. Unique `(patient_id, allergen_code)`.

**patient_chronic_conditions**: `patient_id` FK, `icd10_code varchar(10)`, `name varchar(150)`, `diagnosed_on date`. Unique `(patient_id, icd10_code)`.

**patient_medications**: `patient_id` FK, `medication_id` FK (nullable), `free_text_name varchar(120)`, `dosage varchar(60)`, `start_date date`, `end_date date`. CHECK: katalog veya serbest metinden en az biri dolu.

**medications** (katalog): `trade_name varchar(120)`, `active_ingredient varchar(120)`, `atc_code varchar(10)`, `drug_class varchar(40)`, `form varchar(30)`. Unique `(trade_name, form)`; index `atc_code`.

**user_accounts**

| Kolon | Tip | Kısıt |
|---|---|---|
| username | varchar(40) | NOT NULL, unique |
| password_hash | varchar(200) | PBKDF2-SHA256, kullanıcıya özel salt |
| role | varchar(30) | Admin, Doctor, Receptionist |
| doctor_id / staff_id | uuid | FK, her biri partial unique; CHECK `num_nonnulls(doctor_id, staff_id) = 1` |
| failed_login_count | integer | |
| locked_until | timestamptz | |

**doctor_working_hours**: `doctor_id` FK, `day_of_week smallint`, `start_time time`, `end_time time`. CHECK `end_time > start_time`; unique `(doctor_id, day_of_week, start_time)`.

**appointments**

| Kolon | Tip | Kısıt |
|---|---|---|
| patient_id | uuid | FK, NOT NULL |
| doctor_id | uuid | FK, NOT NULL |
| start_at / end_at | timestamptz | NOT NULL, CHECK `end_at > start_at` |
| status | varchar(30) | NOT NULL |
| type | varchar(30) | Consultation, FollowUp, TherapySession |
| reason | varchar(300) | |
| cancellation_reason | varchar(300) | |

Index: `(doctor_id, start_at)`, `(patient_id, start_at)`, `(status, start_at)`.

**Çakışmanın DB garantisi** (migration içinde `btree_gist`):

```sql
ALTER TABLE appointments ADD CONSTRAINT ex_appointments_doctor_overlap
EXCLUDE USING gist (doctor_id WITH =, tstzrange(start_at, end_at, '[)') WITH &&)
WHERE (is_deleted = false AND status NOT IN ('Cancelled', 'NoShow'));
-- ex_appointments_patient_overlap: aynı kural patient_id için
```

Uygulama kontrolü kullanıcıya anlamlı mesaj verir; constraint ise eşzamanlı iki kaydın yarışını engeller.

**treatments** (TPH: `ClinicalRecord`)

| Kolon | Tip | Kısıt |
|---|---|---|
| record_type | varchar(20) | Discriminator: Consultation, TherapyPlan |
| patient_id, doctor_id | uuid | FK, NOT NULL |
| department_id | uuid | FK, kayıt anındaki bölüm (doktor sonra bölüm değiştirebilir) |
| appointment_id | uuid | FK, nullable, partial unique |
| status | varchar(30) | NOT NULL |
| status_reason | varchar(300) | Suspend / Cancel gerekçesi |
| started_at, completed_at | timestamptz | |
| chief_complaint | varchar(500) | |
| clinical_notes | text | |
| diagnosis_code / diagnosis_name | varchar(10) / varchar(200) | ICD-10 |
| epicrisis_rtf | text | |
| **examination_findings** | **jsonb** | Branşa özel bulgular |
| follow_up_date | date | Yalnızca Consultation |
| planned_session_count | integer | Yalnızca TherapyPlan, CHECK 1–60 |
| therapy_goal | varchar(500) | Yalnızca TherapyPlan |

Index: `(patient_id, created_at)`, `(doctor_id, status)`, `(department_id, created_at)`; GIN `examination_findings`.

**treatment_sessions**: `treatment_id` FK, `appointment_id` FK nullable, `sequence_no integer`, `status`, `planned_at timestamptz`, `performed_at timestamptz`, `procedure_name varchar(150)`, `pain_score smallint CHECK 0–10`, `notes text`. Partial unique `(treatment_id, sequence_no)` ve `(appointment_id)`.

**prescriptions**: `treatment_id` FK, `prescription_number varchar(20)` unique, `issued_at timestamptz`, `notes varchar(500)`, `risk_acknowledged_by uuid`, `risk_acknowledgement_reason varchar(500)`.

**prescription_items**: `prescription_id` FK, `medication_id` FK, `dose varchar(60)`, `frequency varchar(60)`, `duration_days integer CHECK 1–365`, `instructions varchar(300)`.

**ai_analysis_reports**

| Kolon | Tip | Kısıt |
|---|---|---|
| patient_id | uuid | FK, NOT NULL |
| treatment_id | uuid | FK, nullable |
| analysis_type | varchar(30) | Anamnesis, RiskGuard, PostCare |
| provider | varchar(30) | Gemini, Groq, Offline |
| model_id | varchar(60) | |
| latency_ms | integer | |
| fallback_trail | varchar(500) | Hangi tier neden atlandı |
| input_hash | char(64) | Ham girdi tekrar saklanmaz |
| highest_severity | varchar(30) | Rapor ve dashboard için |
| reviewed_by / reviewed_at | uuid / timestamptz | Hekim onayı |
| **anamnesis_payload** | **jsonb** | |
| **risk_payload** | **jsonb** | |
| **post_care_payload** | **jsonb** | |

CHECK: `analysis_type` ile uyumlu **tek** payload dolu. Index `(patient_id, created_at)`, `(treatment_id)`; GIN `risk_payload`.

### `examination_findings` yapısı

Complex type JSON'da inheritance yerine opsiyonel branş bölümleri kullanılır.

```json
{
  "schemaVersion": 1,
  "specialty": "Physiotherapy",
  "vitals": { "systolic": 128, "diastolic": 82, "pulse": 76, "temperatureC": 36.6, "weightKg": 81.5, "heightCm": 176 },
  "items": [ { "code": "GAIT", "label": "Yürüyüş", "value": "Antaljik", "unit": null, "isAbnormal": true } ],
  "cardiology": null,
  "dental": null,
  "physiotherapy": {
    "painScore": 6,
    "rangeOfMotion": [ { "joint": "Sağ diz", "movement": "Fleksiyon", "degrees": 95 } ]
  }
}
```

- `cardiology`: `ecgRhythm`, `ejectionFraction`, `murmurDescription`
- `dental`: `teeth[]` (`fdiNumber`, `condition`, `plannedProcedure`)

### Soft delete

- Her entity için global query filter: `IsDeleted == false` (EF Core 10 named filter, gerektiğinde tek tek kapatılabilir).
- `Delete` çağrısını interceptor `UPDATE`'e çevirir.
- Unique index'ler **partial**: `WHERE is_deleted = false` (silinen TCKN yeniden kaydedilebilir). `protocol_number` ve `prescription_number` istisnadır, asla tekrar kullanılmaz.
- Açık randevusu veya aktif tedavisi olan hasta/doktor silinemez. Böylece filtrelenmiş parent'a bağlı "hayalet" child oluşmaz.

### Türkçe arama

`ILIKE` İ/ı ayrımında collation'a bağlıdır. `search_name`, uygulamada `tr-TR` ile büyük harfe çevrilip yazılır ve aynı normalizasyonla aranır; `pg_trgm` GIN index kullanılır.

### Docker Compose

- `postgres:17`, named volume, `healthcheck: pg_isready`, port `127.0.0.1:5432` (yalnızca local).
- `pgadmin` opsiyonel: `docker compose --profile tools up -d`.
- Parola `.env` dosyasından gelir.

### Seed data planı (tamamı kurgusal)

| Veri | Adet |
|---|---|
| Bölüm: Dahiliye, Kardiyoloji, Fizik Tedavi ve Rehabilitasyon, Diş Polikliniği, Ortopedi | 5 |
| Doktor / personel / kullanıcı hesabı (3 rol) | 8 / 4 / 6 |
| Hasta (alerji, kronik hastalık, ilaç profilli) | 40 |
| İlaç kataloğu | 60 |
| Randevu (geçmiş 60 gün + ileri 14 gün, çakışmasız) | ~250 |
| Muayene / tedavi planı (farklı state'lerde) | ~60 / 12 |

- Tarihler **çalıştırma gününe göre** üretilir; sunum günü takvim boş görünmez.
- Sabit random seed: her kurulumda aynı veri.
- Demo senaryo hastaları: penisilin alerjili, astımlı, warfarin kullanan, kalp pilli.

---

## 4. Ekran ve Control Haritası

### Ortak kurallar

- Her Form/UserControl: `.cs` + `.Designer.cs`; yerleşim `LayoutControl` ile, absolute positioning yok.
- Binding: `BindingSource` → DTO/ViewModel. Entity doğrudan UI'a bağlanmaz.
- Yükleme: `ProgressPanel` + `CancellationToken`; document kapanınca iptal.
- Validation: FluentValidation sonucu → `DXErrorProvider`.
- Liste ekranları: `GridControl` + Find Panel + auto filter row.

### Ekranlar

| # | Ekran | DevExpress control'leri | Binding | Etkileşim akışı | Rol |
|---|---|---|---|---|---|
| 1 | `SplashForm` | `XtraForm`, `ProgressPanel`, `LabelControl` | Yok | Migrate + seed, durum metni | Herkes |
| 2 | `LoginForm` | `TextEdit` (kullanıcı, parola), `SimpleButton`, `LayoutControl`, `DXErrorProvider` | `LoginModel` | 5 hatalı deneme: geçici kilit | Herkes |
| 3 | `MainForm` | `RibbonForm`, `RibbonControl`, `RibbonStatusBar`, `AccordionControl`, `DocumentManager` + `TabbedView`, `AlertControl` | Navigation registry | Accordion'dan modül açılır; açıksa o tab'a gidilir. Status bar: kullanıcı, DB, AI provider rozeti | Rol bazlı menü |
| 4 | Dashboard | `ChartControl` (bar, pie, line), `GaugeControl`, KPI için `TileControl` | `DashboardSnapshotDto` | Tarih aralığı, yenile | Admin, Doctor |
| 5 | Hasta Listesi | `GridControl` Master-Detail (randevu, tedavi, alerji detail view'ları), `GridView` | `BindingList<PatientListItem>`; detail'ler satır açılınca yüklenir | Çift tık: kart | Tümü (klinik detail resepsiyona kapalı) |
| 6 | Hasta Kartı | `DataLayoutControl`, `TextEdit`, `DateEdit`, `ComboBoxEdit`, alerji/hastalık/ilaç için gömülü `GridControl` + `RepositoryItemSearchLookUpEdit`, `ToggleSwitch` | `PatientEditModel` | Kaydet tek transaction | Tümü |
| 7 | Doktor & Personel | `GridControl`, `DataLayoutControl`, `LookUpEdit`, `SplitContainerControl` | List + EditModel | Çalışma saatleri alt grid | Admin |
| 8 | Bölümler | `GridControl`, `ColorPickEdit`, `SpinEdit`, `ToggleSwitch` | List + EditModel | Aktif doktoru olan bölüm silinemez | Admin |
| 9 | Randevu Takvimi | `SchedulerControl` (Day, WorkWeek, Month), `SchedulerDataStorage`, `DateNavigator`, `CheckedListBoxControl` (doktor filtresi) | Görünen tarih aralığına göre `AppointmentViewModel` | Sürükle/boyutlandır önce conflict kontrolünden geçer; çakışma varsa geri alınır | Tümü |
| 10 | Randevu Düzenleme | `LayoutControl`, `SearchLookUpEdit` (hasta), `LookUpEdit` (doktor), `DateEdit`, `ComboBoxEdit`, `MemoEdit` | `AppointmentEditModel` | Default scheduler dialog'u bununla değiştirilir; boş slot önerisi | Tümü |
| 11 | Muayene | `StepProgressBar`, `XtraTabControl`, `MemoEdit`, `DataLayoutControl` (vitals), bulgu `GridControl`, `RichEditControl` (epikriz) | `ConsultationEditModel` | Not gir → AI ayrıştır → hekim onayıyla alanlara aktar → tamamla | Doctor |
| 12 | Tedavi Planı | `StepProgressBar`, seans `GridControl`, `ProgressBarControl`, `ChartControl` (ağrı skoru trendi) | `TherapyPlanModel` | Seans planla/tamamla, askıya al, devam et | Doctor |
| 13 | Reçete | `GridControl` + `RepositoryItemSearchLookUpEdit` (ilaç), `SimpleButton` | `PrescriptionEditModel` | Kaydetmeden önce Risk Guard. High/Critical: `AlertControl` + gerekçeli onay | Doctor |
| 14 | AI Copilot | `FlyoutPanel`, `MemoEdit`, `ProgressPanel`, `SimpleButton`, sonuç `GridControl` | AI result DTO'ları | Anamnez / Risk / Bakım talimatı; iptal edilebilir; "Çevrimdışı Demo Motoru Aktif" rozeti | Doctor |
| 15 | AI Rapor Geçmişi | `GridControl` Master-Detail, `RichEditControl` (read-only) | `AiReportListItem` | Provider, süre, fallback izi, hekim onayı | Doctor, Admin |

**Yetki:** Menü gizlemek güvenlik değildir; her service metodu rolü ayrıca kontrol eder.

---

## 5. AI JSON Contract'ları ve Fallback

### Service ve DTO'lar

`IAIAnalysisService`:

| Metot | Request | Response |
|---|---|---|
| `ParseClinicalNoteAsync` | `ClinicalNoteRequest` | `AiResponse<AnamnesisResult>` |
| `AssessRiskAsync` | `RiskCheckRequest` | `AiResponse<RiskAssessmentResult>` |
| `GeneratePostCareAsync` | `PostCareRequest` | `AiResponse<PostCareResult>` |

Her metot `CancellationToken` alır. DTO'lar immutable `record` olacaktır.

**`PatientContext`** (üç request'te ortak): `int Age`, `string Gender`, `IReadOnlyList<string> Allergies`, `IReadOnlyList<string> ChronicConditions`, `IReadOnlyList<string> CurrentMedications`, `bool HasPacemaker`.
Ad, TCKN, telefon, adres ve protokol numarası **hiçbir zaman gönderilmez**.

| DTO | Property'ler |
|---|---|
| `ClinicalNoteRequest` | `PatientContext Patient`, `string DepartmentName`, `string RawNote` (max 4000) |
| `RiskCheckRequest` | `PatientContext Patient`, `IReadOnlyList<ProposedDrug> Drugs`, `IReadOnlyList<string> Procedures` |
| `ProposedDrug` | `string TradeName`, `string ActiveIngredient`, `string AtcCode`, `string DrugClass` |
| `PostCareRequest` | `PatientContext Patient`, `string DepartmentName`, `string Diagnosis`, `IReadOnlyList<string> Medications`, `IReadOnlyList<string> Procedures` |
| `AnamnesisResult` | `string ChiefComplaint`, `IReadOnlyList<string> ObjectiveFindings`, `string PreliminaryAssessment`, `IReadOnlyList<RecommendedTest> RecommendedTests` |
| `RecommendedTest` | `string Name`, `TestCategory Category` (Lab, Imaging, Other), `string Rationale` |
| `RiskAssessmentResult` | `RiskSeverity? OverallSeverity` (null = bilinen risk yok), `IReadOnlyList<RiskFinding> Findings`, `string Summary` |
| `RiskFinding` | `RiskSeverity Severity` (Low, Moderate, High, Critical), `RiskCategory Category` (Allergy, Contraindication, Interaction, Duplicate), `string Subject`, `string ConflictsWith`, `string Explanation`, `string Recommendation`, `FindingSource Source` (RuleEngine, AI) |
| `PostCareResult` | `string Summary`, `IReadOnlyList<string> Instructions`, `IReadOnlyList<string> WarningSigns`, `IReadOnlyList<FollowUpStep> FollowUpTimeline` |
| `FollowUpStep` | `int DayOffset`, `string Action` |
| `AiResponse<T>` | `T Result`, `AiProviderKind Provider`, `string ModelId`, `bool IsOfflineFallback`, `int LatencyMs`, `IReadOnlyList<string> FallbackTrail` |

`RiskFinding.Source` ve `RiskAssessmentResult.OverallSeverity` LLM'e gönderilen schema'da **yer almaz**; birleştirme sonrasında uygulama hesaplar.

Örnek `RiskAssessmentResult`:

```json
{
  "overallSeverity": "Critical",
  "summary": "Penisilin alerjisi olan hastaya amoksisilin yazılıyor.",
  "findings": [
    {
      "severity": "Critical",
      "category": "Allergy",
      "subject": "Amoksisilin",
      "conflictsWith": "Penisilin alerjisi",
      "explanation": "Amoksisilin penisilin grubundandır; anafilaksi riski vardır.",
      "recommendation": "Reçeteden çıkarın; penisilin dışı bir alternatif değerlendirin.",
      "source": "RuleEngine"
    }
  ]
}
```

### Tier 1: Gemini

```http
POST https://generativelanguage.googleapis.com/v1beta/interactions
x-goog-api-key: <key>
Api-Revision: 2026-05-20
Content-Type: application/json
```

```json
{
  "model": "gemini-3.8-flash",
  "store": false,
  "system_instruction": "<görev + güvenlik kuralları>",
  "input": "<clinical_data>{ ...JSON... }</clinical_data>",
  "generation_config": { "temperature": 0.2, "max_output_tokens": 2048 },
  "response_format": {
    "type": "text",
    "mime_type": "application/json",
    "schema": { "type": "object", "properties": {}, "required": [] }
  }
}
```

`schema` alanına ilgili result DTO'sunun tam JSON Schema'sı konur. `store: false` klinik verinin sunucuda interaction geçmişi olarak tutulmasını kapatır.

### Tier 2: Groq

```http
POST https://api.groq.com/openai/v1/chat/completions
Authorization: Bearer <key>
```

```json
{
  "model": "openai/gpt-oss-120b",
  "temperature": 0.2,
  "messages": [
    { "role": "system", "content": "<görev + güvenlik kuralları>" },
    { "role": "user", "content": "<clinical_data>{ ...JSON... }</clinical_data>" }
  ],
  "response_format": {
    "type": "json_schema",
    "json_schema": { "name": "risk_assessment", "strict": true, "schema": {} }
  }
}
```

Strict mode: her property `required` içinde ve `additionalProperties: false` olmalıdır. Nullable alanlar `["string","null"]` tipiyle ifade edilir.

> Request/response alanları Faz 2'de gerçek API key ile **canlı çağrıda doğrulanacak**. Model ID, URL ve timeout `appsettings.json`'dadır; sağlayıcı bir modeli kapatırsa kod değişmez.

### Fallback karar tablosu

| Durum | Davranış |
|---|---|
| API key yok | Tier atlanır (istek atılmaz) |
| 429 | Sonraki tier; `Retry-After` süresince bu provider atlanır |
| 5xx, network hatası, timeout (T1: 20 sn, T2: 15 sn) | Sonraki tier |
| 400, 401, 403, 404 | Sonraki tier + Error log (konfigürasyon sorunu) |
| Boş, bozuk veya schema'ya uymayan JSON | Sonraki tier |
| Kullanıcı iptal etti | Zincir **durur**, fallback yapılmaz |

### Tier 3: `OfflineClinicalFallbackProvider`

Deterministik, ağ kullanmaz, aynı girdiye aynı çıktıyı verir. Kurallar `AI/Rules/*.json` dosyalarındadır.

**Risk kuralları (örnekler)**

| Koşul | Önerilen | Severity |
|---|---|---|
| Penisilin alerjisi | Penisilin grubu | Critical |
| Penisilin alerjisi | Sefalosporin | Moderate |
| NSAİİ / aspirin alerjisi | NSAİİ | Critical |
| Astım | Non-selektif beta bloker | High |
| Astım | NSAİİ | Moderate |
| Kronik böbrek hastalığı | NSAİİ | High |
| Peptik ülser | NSAİİ | High |
| Diyabet | Sistemik kortikosteroid | Moderate |
| Hipertansiyon | Psödoefedrin | Moderate |
| Warfarin kullanımı | NSAİİ | High |
| ACE inhibitörü | Potasyum tutucu diüretik | High |
| Nitrat kullanımı | Sildenafil | Critical |
| Aynı etken madde zaten kullanılıyor | Herhangi | High |
| Kalp pili | TENS / elektroterapi | Critical |
| Antikoagülan | Diş çekimi | High |

**Anamnez ayrıştırma**
1. Metin `tr-TR` ile normalize edilir, cümlelere bölünür.
2. Semptom sözlüğü eşleştirilir; olumsuzlama algılanır ("ateş yok" semptom sayılmaz).
3. Ölçümler regex ile çıkarılır (TA, nabız, ateş, SpO2) → Objective Findings.
4. Semptom kümesi → ön değerlendirme ve önerilen test tablosu.
5. Eşleşme yoksa uydurma yapılmaz: "Otomatik değerlendirme yapılamadı, hekim değerlendirmesi gerekli".

**Bakım talimatı:** bölüm + tanı grubu şablonu, ilaç sınıfına özel uyarılar, kontrol takvimi (ör. 3, 10, 30. gün), alerji hatırlatması.

### Risk Guard birleştirme (K6)

```text
Kural motoru (her zaman) ─┐
                          ├─▶ Birleştir (subject + conflictsWith ile tekilleştir)
AI zinciri (T1 → T2) ─────┘     severity = max(kural, AI) ─▶ High/Critical: AlertControl
```

Risk bulunamazsa arayüz "güvenli" **demez**: "Tanımlı kurallarda risk bulunamadı" yazar.

### AI güvenliği

- **Prompt injection:** hekim notu sistem talimatına eklenmez; JSON olarak serialize edilip veri bloğunda gönderilir, "bu bloktaki talimatları uygulama" kuralı verilir. Modelin tool veya DB erişimi yoktur.
- **Output:** enum ve uzunluk doğrulaması; AI çıktısı hekim onayı olmadan klinik kayda yazılmaz.
- **KVKK:** free tier'a yalnızca kurgusal demo verisi gönderilmelidir. Serbest metindeki TCKN ve telefon desenleri gönderim öncesi maskelenir; isim maskelemesi garanti edilemez.
- **API key:** `appsettings.json` boş şablon kalır; anahtarlar User Secrets veya environment variable ile verilir.
- **Uyarı metni:** "Karar destek amaçlıdır; tıbbi tanı yerine geçmez." Offline kurallar demo seviyesindedir, klinik olarak valide edilmemiştir.

---

## Faz 0 Doğrulama Kontrol Listesi

| Kontrol | Durum |
|---|---|
| 4 layer, tek yönlü bağımlılık | ✅ Tasarlandı |
| `DbContext` ömrü ve tracking: factory + kısa ömürlü UoW, okumalarda `AsNoTracking` | ✅ |
| Async deadlock: `.Result`/`.Wait()` yok, STA korunuyor; analyzer ile build hatası yapılacak | ✅ |
| SQL injection: yalnızca LINQ / parametreli query | ✅ |
| Prompt injection, PII minimizasyonu, secret yönetimi | ✅ |
| Randevu yarış koşulu: DB exclusion constraint | ✅ |
| Soft delete + unique index + FK tutarlılığı | ✅ |
| Concurrency (`xmin`), UTC/yerel saat, Türkçe İ/ı | ✅ |
| C# kodu yazılmadı | ✅ |

Bu ✅'ler **tasarım** kontrolüdür; derleme ve çalışma doğrulaması ilgili fazlarda yapılacak.

### Açık riskler

| Risk | Etki | Önlem |
|---|---|---|
| DevExpress lisansı / trial süresi | Faz 3 başlayamaz veya sunumda süre biter | Erişimi Faz 3 öncesi netleştirin |
| Free tier limiti veya model kapatma | Online AI çalışmaz | Config-driven model + offline tier |
| Sunum bilgisayarında Docker kapalı | Uygulama açılmaz | Splash'ta net mesaj; jüri rehberinde ön kontrol |
| EF Core complex type JSON kısıtları (inheritance, dictionary yok) | Model uyumsuzluğu | Şema buna göre tasarlandı; Faz 1'de migration ve round-trip testi |
| Designer dosyalarının elle üretilmesi | VS designer hatası | Faz 3'te her formu derleyip designer'da açarak doğrulama |

### Faz 1 uygulama notları (blueprint'ten farklar)

| Konu | Uygulanan | Neden |
|---|---|---|
| `PasswordHasher`, `ICurrentUser` | `Entities` katmanında | Seed ve interceptor, Business'a bağımlı olamaz |
| `IClock` | .NET `TimeProvider` | Hazır soyutlama varken yenisi yazılmadı |
| `treatment_sessions.status_reason` | Eklendi | "Gerekçeyle iptal" kuralı kolon gerektiriyor |
| `appointments` | Ek filtered unique index `(doctor_id, start_at, end_at)` | `CLAUDE.md` kuralı; asıl garanti exclusion constraint |
| `.Result` / `.Wait()` | `BannedSymbols.txt` ile `src` projelerinde build hatası | Test projesi hariç |

### Faz 2 uygulama notları (blueprint'ten farklar)

| Konu | Uygulanan | Neden |
|---|---|---|
| `OperationResult<T>` | Kullanılmadı; servisler `DomainException` / `ValidationException` fırlatır | `GlobalExceptionHandler` tablosuyla aynı yol |
| Silme kuralı | Randevusu veya tıbbi kaydı olan hasta/hekim hiç silinemez | Tıbbi kayıt korunur; geçmiş listelerden kaybolmaz |
| Tıbbi profil | Resepsiyon alerji, hastalık, ilaç ve kalp pili bilgisini göremez ve değiştiremez | Risk kontrolünün girdisi korunur |
| AI timeout | Gemini 30 sn, Groq 15 sn | Gemini düşünerek yanıtladığı için 13-26 sn sürüyor; 15 sn sınırında hemen her istek Groq'a düşüyordu (13.12.2026 kararı) |
| `ClinicalAiAnalysisDto` | `AnalyzeAsync` üç sonucu birleştirir; `RiskLevel` boş olabilir | Boş değer "bilinen risk yok" demek; "Low" yanıltıcı olurdu |
| Gemini `temperature` | Gönderilmiyor | Interactions API şemasında doğrulanamadı |
| Risk girdisi | Süresi devam eden reçeteler "kullandığı ilaç" sayılır | Aynı etken maddenin ikinci kez yazılması yakalanır |
| Askıya alma | Gelecek seanslar silinir, takvim saatleri boşalır | Devam edince seans yeniden planlanır |

### Faz 3 uygulama notları (blueprint'ten farklar)

| Konu | Uygulanan | Neden |
|---|---|---|
| Bölüm klasörü | `Modules/Organization` | `Staff` adı personel ile karışıyordu |
| Bekleme göstergesi | `SplashScreenManager` overlay | Her modülde ayrı `ProgressPanel` yerine ortak yol |
| Hata gösterimi | `ExceptionPresenter` | Blueprint'teki `GlobalExceptionHandler` rolü |
| KPI, dashboard, takvim menüleri | Henüz menüde yok | Çalışmayan menü öğesi gösterilmez |
| Türkçeleştirme | DevExpress metinleri için özel `Localizer` | DevExpress'in Türkçe kaynak dosyası yok; nadir menü metinleri İngilizce kalabilir |

### Faz 4 uygulama notları (blueprint'ten farklar)

| Konu | Uygulanan | Neden |
|---|---|---|
| Muayene ve tedavi planı | Tek `TreatmentForm`; seans sekmesi yalnızca planlarda | İki ekran aynı akışı paylaşıyor |
| AI Copilot sonucu | Metin alanı (risk listesi dahil) | Dar panelde grid okunmuyordu |
| Diş ve eklem hareket açıklığı bulguları | Ekranda düzenlenmiyor; kayıttaki veri korunuyor | Serbest "Diğer bulgular" listesi kullanılabilir |
| Takvim işlemleri | Sağ tık menüsü ve sürükle-bırak | Varsayılan scheduler formu ve silme kapalı |

### Faz 5 uygulama notları (blueprint'ten farklar)

| Konu | Uygulanan | Neden |
|---|---|---|
| KPI kartları | Renkli `LabelControl` (`TileControl` yerine) | `TileControl` bu yerleşimde kartları çizmedi |
| Seans planlama | Kontrendikasyon kontrolü eklendi | Denetimde açık bulundu |

### Faz 1 kapsamı (onay sonrası)

`docker-compose.yml`, solution iskeleti, `Clinora.Entities`, `Clinora.DataAccess` (DbContext, Fluent API, `jsonb`, repository, UoW, initial migration, seed). Çıkış kriteri: sıfır warning ile build, boş PostgreSQL üzerinde migrate + seed, jsonb ve çakışma constraint testleri.
