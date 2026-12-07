using Clinora.Entities.Enums;
using Clinora.Entities.Json;

namespace Clinora.DataAccess.Seed;

/// <summary>Turkish case texts used to generate consultations.</summary>
internal static class SeedClinicalContent
{
    internal sealed record Case(
        string Complaint, string Notes, string Icd10, string Diagnosis, string? Drug, string? Frequency);

    public static IReadOnlyList<Case> CasesFor(string departmentCode) => departmentCode switch
    {
        SeedCatalog.InternalMedicine =>
        [
            new("Boğaz ağrısı ve halsizlik", "İki gündür boğaz ağrısı, ateş 37,8. Farenks hiperemik.",
                "J02.9", "Akut farenjit", "Parasetamol 500 mg", "Günde 3 kez"),
            new("Mide yanması", "Yemek sonrası artan epigastrik yanma. Alarm bulgusu yok.",
                "K21.9", "Gastroözofageal reflü", "Pantoprazol 40 mg", "Sabah aç karnına"),
            new("Yorgunluk", "Bir aydır süren halsizlik, solukluk. Tetkik planlandı.",
                "D50.9", "Demir eksikliği anemisi", "Demir sülfat 80 mg", "Günde 1 kez"),
        ],
        SeedCatalog.Cardiology =>
        [
            new("Çarpıntı", "Efor ile ilişkisiz çarpıntı atakları. Göğüs ağrısı yok.",
                "R00.2", "Palpitasyon", null, null),
            new("Tansiyon yüksekliği", "Evde ölçümlerde 150/95 civarı değerler. Baş ağrısı var.",
                "I10", "Esansiyel hipertansiyon", "Amlodipin 5 mg", "Sabah 1 tablet"),
        ],
        SeedCatalog.Physiotherapy =>
        [
            new("Bel ağrısı", "Üç haftadır mekanik tipte bel ağrısı. Nörolojik defisit yok.",
                "M54.5", "Bel ağrısı", "Parasetamol 500 mg", "Günde 3 kez"),
            new("Boyun ağrısı", "Uzun süre bilgisayar kullanımı sonrası boyun ve omuz ağrısı.",
                "M54.2", "Servikalji", "Tiyokolşikosid 8 mg", "Günde 2 kez"),
        ],
        SeedCatalog.Dental =>
        [
            new("Diş ağrısı", "Sağ alt azı dişinde sıcak-soğuk hassasiyeti.",
                "K02.1", "Dentin çürüğü", "Parasetamol 500 mg", "Gerektiğinde"),
            new("Diş eti kanaması", "Fırçalama sırasında kanama, plak birikimi.",
                "K05.1", "Kronik gingivitis", "Klorheksidin %0,12", "Günde 2 kez gargara"),
        ],
        _ =>
        [
            new("Diz ağrısı", "Merdiven inerken artan sağ diz ağrısı. Efüzyon yok.",
                "M17.1", "Primer gonartroz", "Parasetamol 500 mg", "Günde 3 kez"),
            new("Ayak bileği burkulması", "Dün spor sırasında inversiyon yaralanması, hafif ödem.",
                "S93.4", "Ayak bileği burkulması", "İbuprofen 400 mg", "Günde 2 kez tok karnına"),
        ],
    };

    public static ExaminationFindings CreateFindings(string departmentCode, DateTime measuredAt, Random random)
    {
        var findings = new ExaminationFindings
        {
            Specialty = departmentCode switch
            {
                SeedCatalog.Cardiology => ExaminationSpecialty.Cardiology,
                SeedCatalog.Dental => ExaminationSpecialty.Dental,
                SeedCatalog.Physiotherapy => ExaminationSpecialty.Physiotherapy,
                SeedCatalog.Orthopedics => ExaminationSpecialty.Orthopedics,
                _ => ExaminationSpecialty.General,
            },
            Vitals = new VitalSigns
            {
                MeasuredAt = measuredAt,
                Systolic = random.Next(110, 145),
                Diastolic = random.Next(70, 92),
                Pulse = random.Next(62, 96),
                TemperatureC = 36.2m + (random.Next(0, 9) / 10m),
                OxygenSaturation = random.Next(96, 100),
                WeightKg = random.Next(52, 98),
                HeightCm = random.Next(155, 190),
            },
        };

        switch (findings.Specialty)
        {
            case ExaminationSpecialty.Cardiology:
                findings.Cardiology = new CardiologyFindings
                {
                    EcgPerformed = true,
                    EcgRhythm = "Sinüs ritmi",
                    EjectionFraction = random.Next(55, 66),
                };
                break;
            case ExaminationSpecialty.Dental:
                findings.Dental = new DentalFindings
                {
                    PanoramicXrayTaken = random.Next(2) == 0,
                    Teeth = [new ToothRecord { FdiNumber = 46, Condition = "Çürük", PlannedProcedure = "Kompozit dolgu" }],
                };
                break;
            case ExaminationSpecialty.Physiotherapy:
                findings.Physiotherapy = new PhysiotherapyFindings
                {
                    PainScore = random.Next(4, 8),
                    RangeOfMotion =
                    [
                        new RangeOfMotionMeasurement { Joint = "Lomber omurga", Movement = "Fleksiyon", Degrees = random.Next(35, 60) },
                    ],
                };
                break;
            default:
                findings.Items.Add(new FindingItem
                {
                    Code = "GENEL",
                    Label = "Genel durum",
                    Value = "İyi, bilinç açık",
                });
                break;
        }

        return findings;
    }
}
