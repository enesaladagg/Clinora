using Clinora.Business.Dtos;
using Clinora.Entities.Clinical;
using Clinora.Entities.Common;
using FluentValidation;

namespace Clinora.Business.Validation;

internal abstract class PersonValidator<TModel> : AbstractValidator<TModel>
    where TModel : PersonEditModel
{
    protected PersonValidator(TimeProvider timeProvider)
    {
        RuleFor(m => m.FirstName).NotEmpty().WithMessage("Ad zorunludur.")
            .MaximumLength(60).WithMessage("Ad en fazla 60 karakter olabilir.");
        RuleFor(m => m.LastName).NotEmpty().WithMessage("Soyad zorunludur.")
            .MaximumLength(60).WithMessage("Soyad en fazla 60 karakter olabilir.");
        RuleFor(m => m.NationalId).Must(NationalIdNumber.IsValid)
            .WithMessage("Geçerli bir T.C. kimlik numarası girin.");
        RuleFor(m => m.BirthDate)
            .Must(date => date > new DateOnly(1900, 1, 1) && date <= ClinicTime.Today(timeProvider))
            .WithMessage("Doğum tarihi geçerli değil.");
        RuleFor(m => m.Gender).IsInEnum().WithMessage("Cinsiyet seçin.");
        RuleFor(m => m.Phone).Matches(@"^[0-9 +()-]{7,20}$").When(m => !string.IsNullOrWhiteSpace(m.Phone))
            .WithMessage("Telefon numarası geçerli değil.");
        RuleFor(m => m.Email).EmailAddress().MaximumLength(120).When(m => !string.IsNullOrWhiteSpace(m.Email))
            .WithMessage("E-posta adresi geçerli değil.");
    }
}

internal sealed class PatientValidator : PersonValidator<PatientEditModel>
{
    public PatientValidator(TimeProvider timeProvider)
        : base(timeProvider)
    {
        RuleFor(m => m.Address).MaximumLength(300).WithMessage("Adres en fazla 300 karakter olabilir.");
        RuleFor(m => m.EmergencyContactName).MaximumLength(120).WithMessage("Yakın adı çok uzun.");
        RuleFor(m => m.EmergencyContactPhone).MaximumLength(20).WithMessage("Yakın telefonu çok uzun.");

        RuleFor(m => m.Allergies)
            .Must(list => list.Select(a => a.AllergenCode).Distinct().Count() == list.Count)
            .WithMessage("Aynı alerji birden fazla kez eklenmiş.");
        RuleForEach(m => m.Allergies).ChildRules(allergy =>
        {
            allergy.RuleFor(a => a.AllergenCode).NotEmpty().WithMessage("Alerjen seçin.")
                .MaximumLength(40).WithMessage("Alerjen seçin.");
            allergy.RuleFor(a => a.AllergenName).NotEmpty().WithMessage("Alerjen adı zorunludur.")
                .MaximumLength(100).WithMessage("Alerjen adı en fazla 100 karakter olabilir.");
            allergy.RuleFor(a => a.Reaction).MaximumLength(200).WithMessage("Reaksiyon açıklaması çok uzun.");
        });

        RuleFor(m => m.ChronicConditions)
            .Must(list => list.Select(c => c.Icd10Code).Distinct().Count() == list.Count)
            .WithMessage("Aynı kronik hastalık birden fazla kez eklenmiş.");
        RuleForEach(m => m.ChronicConditions).ChildRules(condition =>
        {
            condition.RuleFor(c => c.Icd10Code).Matches(@"^[A-Z][0-9]{2}(\.[0-9]{1,2})?$")
                .WithMessage("ICD-10 kodu geçerli değil (örnek: J45).");
            condition.RuleFor(c => c.Name).NotEmpty().WithMessage("Hastalık adı zorunludur.")
                .MaximumLength(150).WithMessage("Hastalık adı en fazla 150 karakter olabilir.");
        });

        RuleForEach(m => m.Medications).ChildRules(medication =>
        {
            medication.RuleFor(x => x)
                .Must(x => x.MedicationId is not null || !string.IsNullOrWhiteSpace(x.FreeTextName))
                .WithMessage("Katalogdan ilaç seçin veya ilaç adını yazın.");
            medication.RuleFor(x => x.FreeTextName).MaximumLength(120).WithMessage("İlaç adı çok uzun.");
            medication.RuleFor(x => x.Dosage).MaximumLength(60).WithMessage("Doz açıklaması çok uzun.");
            medication.RuleFor(x => x)
                .Must(x => x.EndDate is null || x.StartDate is null || x.EndDate >= x.StartDate)
                .WithMessage("İlaç bitiş tarihi başlangıçtan önce olamaz.");
        });
    }
}

internal sealed class DoctorValidator : PersonValidator<DoctorEditModel>
{
    public DoctorValidator(TimeProvider timeProvider)
        : base(timeProvider)
    {
        RuleFor(m => m.DepartmentId).NotEmpty().WithMessage("Bölüm seçin.");
        RuleFor(m => m.Title).NotEmpty().WithMessage("Unvan zorunludur.")
            .MaximumLength(30).WithMessage("Unvan en fazla 30 karakter olabilir.");
        RuleFor(m => m.DiplomaNumber).NotEmpty().WithMessage("Diploma numarası zorunludur.")
            .MaximumLength(30).WithMessage("Diploma numarası en fazla 30 karakter olabilir.");
        RuleForEach(m => m.WorkingHours).Must(h => h.EndTime > h.StartTime)
            .WithMessage("Çalışma bitiş saati başlangıçtan sonra olmalıdır.");
        RuleFor(m => m.WorkingHours)
            .Must(hours => !hours.Any(a => hours.Any(b =>
                !ReferenceEquals(a, b) && a.DayOfWeek == b.DayOfWeek && a.StartTime < b.EndTime && b.StartTime < a.EndTime)))
            .WithMessage("Aynı güne ait çalışma saatleri çakışıyor.");
    }
}

internal sealed class StaffValidator : PersonValidator<StaffEditModel>
{
    public StaffValidator(TimeProvider timeProvider)
        : base(timeProvider)
    {
        RuleFor(m => m.Position).IsInEnum().WithMessage("Görev seçin.");
        RuleFor(m => m.HireDate)
            .Must((model, date) => date > model.BirthDate && date <= ClinicTime.Today(timeProvider).AddYears(1))
            .WithMessage("İşe giriş tarihi geçerli değil.");
    }
}

internal sealed class DepartmentValidator : AbstractValidator<DepartmentEditModel>
{
    public DepartmentValidator()
    {
        RuleFor(m => m.Code).NotEmpty().WithMessage("Bölüm kodu zorunludur.")
            .MaximumLength(10).WithMessage("Bölüm kodu en fazla 10 karakter olabilir.");
        RuleFor(m => m.Name).NotEmpty().WithMessage("Bölüm adı zorunludur.")
            .MaximumLength(100).WithMessage("Bölüm adı en fazla 100 karakter olabilir.");
        RuleFor(m => m.DefaultAppointmentMinutes).InclusiveBetween(5, 240)
            .WithMessage("Randevu süresi 5 ile 240 dakika arasında olmalıdır.");
    }
}

internal sealed class AppointmentValidator : AbstractValidator<AppointmentEditModel>
{
    public AppointmentValidator()
    {
        RuleFor(m => m.PatientId).NotEmpty().WithMessage("Hasta seçin.");
        RuleFor(m => m.DoctorId).NotEmpty().WithMessage("Hekim seçin.");
        RuleFor(m => m.StartAt).Must(d => d.Kind == DateTimeKind.Utc).WithMessage("Başlangıç zamanı UTC olmalıdır.");
        RuleFor(m => m.EndAt)
            .Must((model, end) => end.Kind == DateTimeKind.Utc && end > model.StartAt)
            .WithMessage("Bitiş saati başlangıçtan sonra olmalıdır.");
        RuleFor(m => m.EndAt)
            .Must((model, end) => end - model.StartAt <= TimeSpan.FromHours(4))
            .WithMessage("Bir randevu en fazla 4 saat sürebilir.");
        RuleFor(m => m.Type).IsInEnum().WithMessage("Randevu türü seçin.");
        RuleFor(m => m.Reason).MaximumLength(300).WithMessage("Açıklama en fazla 300 karakter olabilir.");
    }
}

internal sealed class ClinicalDataValidator : AbstractValidator<ClinicalDataModel>
{
    public ClinicalDataValidator()
    {
        RuleFor(m => m.TreatmentId).NotEmpty().WithMessage("Tedavi kaydı seçin.");
        RuleFor(m => m.ChiefComplaint).MaximumLength(500).WithMessage("Şikâyet en fazla 500 karakter olabilir.");
        RuleFor(m => m.ClinicalNotes).MaximumLength(20_000).WithMessage("Klinik not çok uzun.");
        RuleFor(m => m.DiagnosisCode).Matches(@"^[A-Z][0-9]{2}(\.[0-9]{1,2})?$")
            .When(m => !string.IsNullOrWhiteSpace(m.DiagnosisCode))
            .WithMessage("ICD-10 tanı kodu geçerli değil.");
        RuleFor(m => m.DiagnosisName).MaximumLength(200).WithMessage("Tanı adı çok uzun.");

        When(m => m.Findings?.Vitals is not null, () =>
        {
            RuleFor(m => m.Findings!.Vitals!.Systolic).InclusiveBetween(40, 300).WithMessage("Sistolik tansiyon aralık dışı.");
            RuleFor(m => m.Findings!.Vitals!.Diastolic).InclusiveBetween(20, 200).WithMessage("Diastolik tansiyon aralık dışı.");
            RuleFor(m => m.Findings!.Vitals!.Pulse).InclusiveBetween(20, 250).WithMessage("Nabız aralık dışı.");
            RuleFor(m => m.Findings!.Vitals!.TemperatureC).InclusiveBetween(30m, 45m).WithMessage("Ateş aralık dışı.");
            RuleFor(m => m.Findings!.Vitals!.OxygenSaturation).InclusiveBetween(40, 100).WithMessage("SpO2 aralık dışı.");
        });
        RuleFor(m => m.Findings!.Physiotherapy!.PainScore).InclusiveBetween(0, 10)
            .When(m => m.Findings?.Physiotherapy is not null).WithMessage("Ağrı skoru 0-10 arasında olmalıdır.");
    }
}

internal sealed class TherapyPlanValidator : AbstractValidator<TherapyPlanModel>
{
    public TherapyPlanValidator()
    {
        RuleFor(m => m.PatientId).NotEmpty().WithMessage("Hasta seçin.");
        RuleFor(m => m.PlannedSessionCount).InclusiveBetween(1, MultiSessionTherapyPlan.MaxSessionCount)
            .WithMessage($"Seans sayısı 1 ile {MultiSessionTherapyPlan.MaxSessionCount} arasında olmalıdır.");
        RuleFor(m => m.TherapyGoal).NotEmpty().WithMessage("Tedavi hedefi zorunludur.")
            .MaximumLength(500).WithMessage("Tedavi hedefi en fazla 500 karakter olabilir.");
        RuleFor(m => m.ChiefComplaint).MaximumLength(500).WithMessage("Şikâyet çok uzun.");
        RuleFor(m => m.DiagnosisCode).MaximumLength(10).WithMessage("Tanı kodu çok uzun.");
        RuleFor(m => m.DiagnosisName).MaximumLength(200).WithMessage("Tanı adı çok uzun.");
    }
}

internal sealed class SessionScheduleValidator : AbstractValidator<SessionScheduleModel>
{
    public SessionScheduleValidator()
    {
        RuleFor(m => m.TreatmentId).NotEmpty().WithMessage("Tedavi planı seçin.");
        RuleFor(m => m.StartAt).Must(d => d.Kind == DateTimeKind.Utc).WithMessage("Seans zamanı UTC olmalıdır.");
        RuleFor(m => m.ProcedureName).NotEmpty().WithMessage("İşlem adı zorunludur.")
            .MaximumLength(150).WithMessage("İşlem adı en fazla 150 karakter olabilir.");
    }
}

internal sealed class PrescriptionValidator : AbstractValidator<PrescriptionRequest>
{
    public PrescriptionValidator()
    {
        RuleFor(m => m.TreatmentId).NotEmpty().WithMessage("Tedavi kaydı seçin.");
        RuleFor(m => m.Notes).MaximumLength(500).WithMessage("Reçete notu çok uzun.");
        RuleFor(m => m.Items).NotEmpty().WithMessage("Reçeteye en az bir ilaç ekleyin.");
        RuleFor(m => m.RiskAcknowledgementReason).MaximumLength(500).WithMessage("Onay gerekçesi çok uzun.");
        RuleForEach(m => m.Items).ChildRules(item =>
        {
            item.RuleFor(i => i.MedicationId).NotEmpty().WithMessage("İlaç seçin.");
            item.RuleFor(i => i.Dose).NotEmpty().WithMessage("Doz zorunludur.")
                .MaximumLength(60).WithMessage("Doz en fazla 60 karakter olabilir.");
            item.RuleFor(i => i.Frequency).NotEmpty().WithMessage("Kullanım sıklığı zorunludur.")
                .MaximumLength(60).WithMessage("Kullanım sıklığı en fazla 60 karakter olabilir.");
            item.RuleFor(i => i.DurationDays).InclusiveBetween(1, 365).WithMessage("Süre 1-365 gün olmalıdır.");
            item.RuleFor(i => i.Instructions).MaximumLength(300).WithMessage("Kullanım talimatı çok uzun.");
        });
    }
}

internal sealed class LabOrderValidator : AbstractValidator<LabOrderRequest>
{
    public LabOrderValidator()
    {
        RuleFor(m => m.TreatmentId).NotEmpty().WithMessage("Tedavi kaydı seçin.");
        RuleFor(m => m.TestCodes).NotEmpty().WithMessage("En az bir tetkik seçin.");
        RuleForEach(m => m.TestCodes).Must(code => LabTestCatalog.All.Any(t => t.Code == code))
            .WithMessage("Seçilen tetkiklerden biri listede yok.");
        RuleFor(m => m.Notes).MaximumLength(300).WithMessage("İstem notu en fazla 300 karakter olabilir.");
    }
}

internal sealed class LabResultsValidator : AbstractValidator<LabResultsModel>
{
    public LabResultsValidator()
    {
        RuleFor(m => m.OrderId).NotEmpty().WithMessage("Tetkik istemi seçin.");
        RuleFor(m => m.Values).Must(values => values.Values.Any(v => v is not null)).WithMessage("En az bir sonuç girin.");
        RuleFor(m => m.Values).Must(values => values.Values.All(v => v is null or (>= 0 and <= LabResult.MaxValue)))
            .WithMessage($"Sonuçlar 0 ile {LabResult.MaxValue:0} arasında olmalıdır.");
    }
}

internal sealed class ImagingOrderValidator : AbstractValidator<ImagingOrderRequest>
{
    public ImagingOrderValidator()
    {
        RuleFor(m => m.TreatmentId).NotEmpty().WithMessage("Tedavi kaydı seçin.");
        RuleFor(m => m.Modality).IsInEnum().WithMessage("Görüntüleme yöntemini seçin.");
        RuleFor(m => m.Side).IsInEnum().WithMessage("Tarafı seçin.");
        RuleFor(m => m.BodyPart).NotEmpty().WithMessage("Bölgeyi seçin veya yazın.")
            .MaximumLength(60).WithMessage("Bölge en fazla 60 karakter olabilir.");
        RuleFor(m => m.Question).NotEmpty().WithMessage("Çekimin yanıtlaması gereken soruyu yazın.")
            .MaximumLength(500).WithMessage("Klinik soru en fazla 500 karakter olabilir.");
        RuleFor(m => m.RiskReason).MaximumLength(500).WithMessage("Gerekçe en fazla 500 karakter olabilir.");
    }
}

internal sealed class ImagingReportValidator : AbstractValidator<ImagingReportModel>
{
    public ImagingReportValidator()
    {
        RuleFor(m => m.OrderId).NotEmpty().WithMessage("Görüntüleme istemi seçin.");
        RuleFor(m => m.PerformedOn).NotNull().WithMessage("Çekim tarihini girin.");
        RuleFor(m => m.Facility).MaximumLength(120).WithMessage("Çekim yeri en fazla 120 karakter olabilir.");
        RuleFor(m => m.ReportedBy).NotEmpty().WithMessage("Raporu yazan hekimi girin.")
            .MaximumLength(120).WithMessage("Hekim adı en fazla 120 karakter olabilir.");
        RuleFor(m => m.Technique).MaximumLength(500).WithMessage("Teknik en fazla 500 karakter olabilir.");
        RuleFor(m => m.Findings).NotEmpty().WithMessage("Bulguları yazın.")
            .MaximumLength(4000).WithMessage("Bulgular en fazla 4000 karakter olabilir.");
        RuleFor(m => m.Conclusion).NotEmpty().WithMessage("Sonucu yazın.")
            .MaximumLength(2000).WithMessage("Sonuç en fazla 2000 karakter olabilir.");
        RuleForEach(m => m.NewImages).Must(i => i.FileName.Length is > 0 and <= 200)
            .WithMessage("Görüntü dosyasının adı en fazla 200 karakter olabilir.");
    }
}
