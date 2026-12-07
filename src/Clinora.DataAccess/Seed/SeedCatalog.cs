using Clinora.Entities.Enums;
using Clinora.Entities.Medical;
using Clinora.Entities.Organization;

namespace Clinora.DataAccess.Seed;

/// <summary>Reference data: departments and the demo drug catalogue.</summary>
internal static class SeedCatalog
{
    public const string InternalMedicine = "DAH";
    public const string Cardiology = "KAR";
    public const string Physiotherapy = "FTR";
    public const string Dental = "DIS";
    public const string Orthopedics = "ORT";

    public static List<Department> CreateDepartments() =>
    [
        Department(InternalMedicine, "Dahiliye", false, 20, 0x2E86DE),
        Department(Cardiology, "Kardiyoloji", false, 30, 0xE74C3C),
        Department(Physiotherapy, "Fizik Tedavi ve Rehabilitasyon", true, 45, 0x27AE60),
        Department(Dental, "Diş Polikliniği", true, 45, 0x8E44AD),
        Department(Orthopedics, "Ortopedi", false, 20, 0xE67E22),
    ];

    public static List<Medication> CreateMedications() =>
    [
        Drug("Amoksisilin 500 mg", "Amoksisilin", "J01CA04", DrugClass.Penicillin, MedicationForm.Capsule),
        Drug("Amoksisilin/Klavulanat 1000 mg", "Amoksisilin + Klavulanik asit", "J01CR02", DrugClass.Penicillin),
        Drug("Ampisilin 500 mg", "Ampisilin", "J01CA01", DrugClass.Penicillin, MedicationForm.Capsule),
        Drug("Fenoksimetilpenisilin 1000 mg", "Fenoksimetilpenisilin", "J01CE02", DrugClass.Penicillin),
        Drug("Sefuroksim 500 mg", "Sefuroksim aksetil", "J01DC02", DrugClass.Cephalosporin),
        Drug("Sefiksim 400 mg", "Sefiksim", "J01DD08", DrugClass.Cephalosporin),
        Drug("Sefaleksin 500 mg", "Sefaleksin", "J01DB01", DrugClass.Cephalosporin, MedicationForm.Capsule),
        Drug("Azitromisin 500 mg", "Azitromisin", "J01FA10", DrugClass.Macrolide),
        Drug("Klaritromisin 500 mg", "Klaritromisin", "J01FA09", DrugClass.Macrolide),
        Drug("Siprofloksasin 500 mg", "Siprofloksasin", "J01MA02", DrugClass.Fluoroquinolone),
        Drug("Levofloksasin 500 mg", "Levofloksasin", "J01MA12", DrugClass.Fluoroquinolone),
        Drug("Metronidazol 500 mg", "Metronidazol", "P01AB01", DrugClass.Nitroimidazole),
        Drug("İbuprofen 400 mg", "İbuprofen", "M01AE01", DrugClass.Nsaid),
        Drug("Naproksen 550 mg", "Naproksen sodyum", "M01AE02", DrugClass.Nsaid),
        Drug("Diklofenak 75 mg", "Diklofenak", "M01AB05", DrugClass.Nsaid),
        Drug("Meloksikam 15 mg", "Meloksikam", "M01AC06", DrugClass.Nsaid),
        Drug("Selekoksib 200 mg", "Selekoksib", "M01AH01", DrugClass.Nsaid, MedicationForm.Capsule),
        Drug("Deksketoprofen 25 mg", "Deksketoprofen", "M01AE17", DrugClass.Nsaid),
        Drug("Parasetamol 500 mg", "Parasetamol", "N02BE01", DrugClass.Analgesic),
        Drug("Tramadol 50 mg", "Tramadol", "N02AX02", DrugClass.OpioidAnalgesic, MedicationForm.Capsule),
        Drug("Propranolol 40 mg", "Propranolol", "C07AA05", DrugClass.NonSelectiveBetaBlocker),
        Drug("Karvedilol 12,5 mg", "Karvedilol", "C07AG02", DrugClass.NonSelectiveBetaBlocker),
        Drug("Bisoprolol 5 mg", "Bisoprolol", "C07AB07", DrugClass.SelectiveBetaBlocker),
        Drug("Metoprolol 50 mg", "Metoprolol", "C07AB02", DrugClass.SelectiveBetaBlocker),
        Drug("Ramipril 5 mg", "Ramipril", "C09AA05", DrugClass.AceInhibitor),
        Drug("Enalapril 10 mg", "Enalapril", "C09AA02", DrugClass.AceInhibitor),
        Drug("Losartan 50 mg", "Losartan", "C09CA01", DrugClass.AngiotensinReceptorBlocker),
        Drug("Valsartan 160 mg", "Valsartan", "C09CA03", DrugClass.AngiotensinReceptorBlocker),
        Drug("Spironolakton 25 mg", "Spironolakton", "C03DA01", DrugClass.PotassiumSparingDiuretic),
        Drug("Hidroklorotiyazid 25 mg", "Hidroklorotiyazid", "C03AA03", DrugClass.Diuretic),
        Drug("Furosemid 40 mg", "Furosemid", "C03CA01", DrugClass.Diuretic),
        Drug("Amlodipin 5 mg", "Amlodipin", "C08CA01", DrugClass.CalciumChannelBlocker),
        Drug("Varfarin 5 mg", "Varfarin", "B01AA03", DrugClass.Anticoagulant),
        Drug("Apiksaban 5 mg", "Apiksaban", "B01AF02", DrugClass.Anticoagulant),
        Drug("Rivaroksaban 20 mg", "Rivaroksaban", "B01AF01", DrugClass.Anticoagulant),
        Drug("Asetilsalisilik asit 100 mg", "Asetilsalisilik asit", "B01AC06", DrugClass.Antiplatelet),
        Drug("Klopidogrel 75 mg", "Klopidogrel", "B01AC04", DrugClass.Antiplatelet),
        Drug("Nitrogliserin 0,4 mg", "Gliseril trinitrat", "C01DA02", DrugClass.Nitrate, MedicationForm.Spray),
        Drug("İzosorbid mononitrat 60 mg", "İzosorbid mononitrat", "C01DA14", DrugClass.Nitrate),
        Drug("Sildenafil 50 mg", "Sildenafil", "G04BE03", DrugClass.Pde5Inhibitor),
        Drug("Metilprednizolon 16 mg", "Metilprednizolon", "H02AB04", DrugClass.SystemicCorticosteroid),
        Drug("Prednizolon 5 mg", "Prednizolon", "H02AB06", DrugClass.SystemicCorticosteroid),
        Drug("Deksametazon 8 mg", "Deksametazon", "H02AB02", DrugClass.SystemicCorticosteroid, MedicationForm.Injection),
        Drug("Psödoefedrin 60 mg", "Psödoefedrin", "R01BA02", DrugClass.Decongestant),
        Drug("Metformin 1000 mg", "Metformin", "A10BA02", DrugClass.Antidiabetic),
        Drug("Gliklazid 60 mg", "Gliklazid", "A10BB09", DrugClass.Antidiabetic),
        Drug("Empagliflozin 10 mg", "Empagliflozin", "A10BK03", DrugClass.Antidiabetic),
        Drug("Atorvastatin 20 mg", "Atorvastatin", "C10AA05", DrugClass.Statin),
        Drug("Rosuvastatin 10 mg", "Rosuvastatin", "C10AA07", DrugClass.Statin),
        Drug("Omeprazol 20 mg", "Omeprazol", "A02BC01", DrugClass.ProtonPumpInhibitor, MedicationForm.Capsule),
        Drug("Pantoprazol 40 mg", "Pantoprazol", "A02BC02", DrugClass.ProtonPumpInhibitor),
        Drug("Salbutamol 100 mcg", "Salbutamol", "R03AC02", DrugClass.Bronchodilator, MedicationForm.Inhaler),
        Drug("Budesonid 200 mcg", "Budesonid", "R03BA02", DrugClass.InhaledCorticosteroid, MedicationForm.Inhaler),
        Drug("Tiyokolşikosid 8 mg", "Tiyokolşikosid", "M03BX05", DrugClass.MuscleRelaxant),
        Drug("Siklobenzaprin 10 mg", "Siklobenzaprin", "M03BX08", DrugClass.MuscleRelaxant),
        Drug("Setirizin 10 mg", "Setirizin", "R06AE07", DrugClass.Antihistamine),
        Drug("Loratadin 10 mg", "Loratadin", "R06AX13", DrugClass.Antihistamine),
        Drug("Levotiroksin 50 mcg", "Levotiroksin", "H03AA01", DrugClass.ThyroidHormone),
        Drug("Sertralin 50 mg", "Sertralin", "N06AB06", DrugClass.Antidepressant),
        Drug("Klorheksidin %0,12", "Klorheksidin", "A01AB03", DrugClass.Antiseptic, MedicationForm.Mouthwash),
        Drug("Artikain/Adrenalin %4", "Artikain + Adrenalin", "N01BB58", DrugClass.LocalAnesthetic, MedicationForm.Injection),
        Drug("Kolekalsiferol 1000 IU", "Kolekalsiferol", "A11CC05", DrugClass.Supplement),
        Drug("Demir sülfat 80 mg", "Demir(II) sülfat", "B03AA07", DrugClass.Supplement),
        Drug("Sumatriptan 50 mg", "Sumatriptan", "N02CC01", DrugClass.Triptan),
    ];

    private static Department Department(string code, string name, bool multiSession, int minutes, int rgb) => new()
    {
        Code = code,
        Name = name,
        SupportsMultiSession = multiSession,
        DefaultAppointmentMinutes = minutes,
        ColorArgb = unchecked((int)0xFF000000) | rgb,
    };

    private static Medication Drug(
        string tradeName, string ingredient, string atc, DrugClass drugClass,
        MedicationForm form = MedicationForm.Tablet) => new()
        {
            TradeName = tradeName,
            ActiveIngredient = ingredient,
            AtcCode = atc,
            DrugClass = drugClass,
            Form = form,
        };
}
