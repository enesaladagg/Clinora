using Clinora.Business.Dtos;
using Clinora.Business.Validation;
using Clinora.Entities.Enums;
using Clinora.Entities.Json;
using FluentValidation;

namespace Clinora.Tests.Business;

/// <summary>The form rules without a database: a valid model passes and each broken field is named.</summary>
public sealed class ValidationTests
{
    private const string ValidNationalId = "10000000146";

    private static readonly DateTime Start = new(2027, 3, 1, 8, 0, 0, DateTimeKind.Utc);

    private static PatientEditModel Patient() => new()
    {
        FirstName = "Deneme",
        LastName = "Hasta",
        NationalId = ValidNationalId,
        BirthDate = new DateOnly(1990, 5, 4),
        Gender = Gender.Female,
    };

    private static AppointmentEditModel Appointment() => new()
    {
        PatientId = Guid.NewGuid(), DoctorId = Guid.NewGuid(), StartAt = Start, EndAt = Start.AddMinutes(20),
    };

    private static PrescriptionItemModel Item() => new()
    {
        MedicationId = Guid.NewGuid(), Dose = "1 tablet", Frequency = "Günde 2 kez", DurationDays = 5,
    };

    private static void Refused<T>(IValidator<T> validator, T model, string property)
    {
        var errors = validator.Validate(model).Errors;
        Assert.Contains(errors, e => e.PropertyName.StartsWith(property, StringComparison.Ordinal));
    }

    [Fact]
    public void Valid_models_pass()
    {
        Assert.True(new PatientValidator(TimeProvider.System).Validate(Patient()).IsValid);
        Assert.True(new AppointmentValidator().Validate(Appointment()).IsValid);
        Assert.True(new PrescriptionValidator().Validate(
            new PrescriptionRequest { TreatmentId = Guid.NewGuid(), Items = [Item()] }).IsValid);
    }

    [Theory]
    [InlineData("")]
    [InlineData("12345678901")]
    [InlineData("1000000014")]
    [InlineData("1000000014a")]
    [InlineData("00000000146")]
    public void A_wrong_national_id_is_refused(string nationalId)
    {
        var model = Patient();
        model.NationalId = nationalId;
        Refused(new PatientValidator(TimeProvider.System), model, nameof(model.NationalId));
    }

    [Fact]
    public void Patient_fields_are_checked_one_by_one()
    {
        var validator = new PatientValidator(TimeProvider.System);
        void Broken(Action<PatientEditModel> change, string property)
        {
            var model = Patient();
            change(model);
            Refused(validator, model, property);
        }

        Broken(m => m.FirstName = " ", nameof(PatientEditModel.FirstName));
        Broken(m => m.LastName = new string('a', 61), nameof(PatientEditModel.LastName));
        Broken(m => m.BirthDate = DateOnly.FromDateTime(DateTime.Today.AddDays(2)), nameof(PatientEditModel.BirthDate));
        Broken(m => m.Phone = "telefon", nameof(PatientEditModel.Phone));
        Broken(m => m.Email = "adres", nameof(PatientEditModel.Email));
        Broken(m => m.Gender = (Gender)99, nameof(PatientEditModel.Gender));
    }

    [Fact]
    public void An_appointment_ends_after_it_starts_and_within_four_hours()
    {
        var validator = new AppointmentValidator();
        var model = Appointment();
        model.EndAt = model.StartAt;
        Refused(validator, model, nameof(model.EndAt));
        model.EndAt = model.StartAt.AddHours(5);
        Refused(validator, model, nameof(model.EndAt));
        model = Appointment();
        model.DoctorId = Guid.Empty;
        Refused(validator, model, nameof(model.DoctorId));
    }

    [Theory]
    [InlineData(39, true)]
    [InlineData(40, false)]
    [InlineData(300, false)]
    [InlineData(301, true)]
    public void Blood_pressure_has_limits(int systolic, bool refused)
    {
        var model = new ClinicalDataModel
        {
            TreatmentId = Guid.NewGuid(),
            Findings = new ExaminationFindings { Vitals = new VitalSigns { Systolic = systolic } },
        };
        Assert.Equal(!refused, new ClinicalDataValidator().Validate(model).IsValid);
    }

    [Theory]
    [InlineData("J45", true)]
    [InlineData("M54.5", true)]
    [InlineData("54.5", false)]
    [InlineData("j45", false)]
    public void Diagnosis_codes_follow_icd10(string code, bool valid)
        => Assert.Equal(valid, new ClinicalDataValidator().Validate(
            new ClinicalDataModel { TreatmentId = Guid.NewGuid(), DiagnosisCode = code }).IsValid);

    [Fact]
    public void A_prescription_needs_complete_items()
    {
        var validator = new PrescriptionValidator();
        var model = new PrescriptionRequest { TreatmentId = Guid.NewGuid(), Items = [] };
        Refused(validator, model, nameof(model.Items));
        foreach (var change in new Action<PrescriptionItemModel>[]
                 {
                     i => i.MedicationId = Guid.Empty, i => i.Dose = "", i => i.Frequency = "",
                     i => i.DurationDays = 0, i => i.DurationDays = 366,
                 })
        {
            var item = Item();
            change(item);
            Refused(validator, new PrescriptionRequest { TreatmentId = Guid.NewGuid(), Items = [item] }, "Items[0]");
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1000)]
    public void A_plan_has_a_sensible_number_of_sessions(int count)
        => Refused(
            new TherapyPlanValidator(),
            new TherapyPlanModel { PatientId = Guid.NewGuid(), PlannedSessionCount = count, TherapyGoal = "x" },
            nameof(TherapyPlanModel.PlannedSessionCount));
}
