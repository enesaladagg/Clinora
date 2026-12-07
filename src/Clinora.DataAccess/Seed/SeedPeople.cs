using System.Globalization;
using Clinora.Entities.Common;
using Clinora.Entities.Enums;
using Clinora.Entities.Medical;
using Clinora.Entities.Organization;
using Clinora.Entities.People;
using Clinora.Entities.Security;

namespace Clinora.DataAccess.Seed;

/// <summary>
/// Entirely fictitious people. National ids use an artificial 10000xxxx range with a valid checksum.
/// </summary>
internal static class SeedPeople
{
    private static readonly (string First, string Last, Gender Gender, int BirthYear)[] PatientNames =
    [
        // The first four are the scripted demo patients, see AssignDemoProfiles.
        ("Ayşe", "Yılmaz", Gender.Female, 1988), ("Mehmet", "Kaya", Gender.Male, 1975),
        ("Fatma", "Demir", Gender.Female, 1956), ("Ali", "Çelik", Gender.Male, 1949),
        ("Zeynep", "Şahin", Gender.Female, 1995), ("Mustafa", "Yıldız", Gender.Male, 1982),
        ("Emine", "Yıldırım", Gender.Female, 1969), ("Hüseyin", "Öztürk", Gender.Male, 1971),
        ("Hatice", "Aydın", Gender.Female, 1963), ("İbrahim", "Özdemir", Gender.Male, 1990),
        ("Elif", "Arslan", Gender.Female, 2001), ("Ahmet", "Doğan", Gender.Male, 1984),
        ("Merve", "Kılıç", Gender.Female, 1992), ("Hasan", "Aslan", Gender.Male, 1958),
        ("Büşra", "Çetin", Gender.Female, 1998), ("İsmail", "Kara", Gender.Male, 1967),
        ("Esra", "Koç", Gender.Female, 1986), ("Osman", "Kurt", Gender.Male, 1952),
        ("Kübra", "Özkan", Gender.Female, 1994), ("Yusuf", "Şimşek", Gender.Male, 2003),
        ("Sultan", "Polat", Gender.Female, 1960), ("Murat", "Korkmaz", Gender.Male, 1979),
        ("Gamze", "Erdoğan", Gender.Female, 1989), ("Ömer", "Güneş", Gender.Male, 1996),
        ("Tuğba", "Aksoy", Gender.Female, 1983), ("Ramazan", "Bulut", Gender.Male, 1965),
        ("Derya", "Taş", Gender.Female, 1977), ("Serkan", "Güler", Gender.Male, 1987),
        ("Songül", "Yavuz", Gender.Female, 1973), ("Emre", "Turan", Gender.Male, 1999),
        ("Pınar", "Çakır", Gender.Female, 1991), ("Burak", "Acar", Gender.Male, 1993),
        ("Sevgi", "Işık", Gender.Female, 1954), ("Kemal", "Ünal", Gender.Male, 1961),
        ("Aslı", "Keskin", Gender.Female, 2000), ("Volkan", "Avcı", Gender.Male, 1980),
        ("Nurcan", "Sarı", Gender.Female, 1970), ("Onur", "Tekin", Gender.Male, 1997),
        ("Gülşen", "Bozkurt", Gender.Female, 1966), ("Cem", "Uysal", Gender.Male, 1985),
    ];

    public static List<Doctor> CreateDoctors(IReadOnlyList<Department> departments)
    {
        Doctor Create(int index, string department, string title, string first, string last, Gender gender, int year)
            => new()
            {
                DepartmentId = departments.Single(d => d.Code == department).Id,
                Title = title,
                FirstName = first,
                LastName = last,
                Gender = gender,
                BirthDate = new DateOnly(year, (index % 12) + 1, (index * 3 % 27) + 1),
                NationalId = NationalId(100001000 + index),
                Phone = Phone(100 + index),
                Email = $"hekim{index + 1}@clinora.example",
                DiplomaNumber = string.Create(CultureInfo.InvariantCulture, $"DPL-{240100 + index}"),
            };

        return
        [
            Create(0, SeedCatalog.InternalMedicine, "Uzm. Dr.", "Selin", "Aydın", Gender.Female, 1981),
            Create(1, SeedCatalog.InternalMedicine, "Uzm. Dr.", "Kerem", "Yalçın", Gender.Male, 1986),
            Create(2, SeedCatalog.Cardiology, "Prof. Dr.", "Orhan", "Şahin", Gender.Male, 1968),
            Create(3, SeedCatalog.Cardiology, "Doç. Dr.", "Nilay", "Eren", Gender.Female, 1978),
            Create(4, SeedCatalog.Physiotherapy, "Uzm. Dr.", "Deniz", "Arslan", Gender.Female, 1983),
            Create(5, SeedCatalog.Physiotherapy, "Uzm. Dr.", "Tolga", "Başaran", Gender.Male, 1989),
            Create(6, SeedCatalog.Dental, "Dt.", "Ece", "Karaca", Gender.Female, 1992),
            Create(7, SeedCatalog.Orthopedics, "Op. Dr.", "Barış", "Güven", Gender.Male, 1976),
        ];
    }

    /// <summary>Monday to Friday, morning and afternoon blocks.</summary>
    public static IEnumerable<DoctorWorkingHour> CreateWorkingHours(IEnumerable<Doctor> doctors)
        => from doctor in doctors
           from day in Enumerable.Range((int)DayOfWeek.Monday, 5)
           from block in SeedSlotBook.WorkingBlocks
           select new DoctorWorkingHour
           {
               DoctorId = doctor.Id,
               DayOfWeek = (DayOfWeek)day,
               StartTime = block.Start,
               EndTime = block.End,
           };

    public static List<ClinicStaff> CreateStaff()
    {
        ClinicStaff Create(int index, string first, string last, Gender gender, StaffPosition position) => new()
        {
            FirstName = first,
            LastName = last,
            Gender = gender,
            Position = position,
            BirthDate = new DateOnly(1985 + index, (index % 12) + 1, 10 + index),
            HireDate = new DateOnly(2021 + index, 3, 1),
            NationalId = NationalId(100002000 + index),
            Phone = Phone(200 + index),
            Email = $"personel{index + 1}@clinora.example",
        };

        return
        [
            Create(0, "Gizem", "Aktaş", Gender.Female, StaffPosition.Manager),
            Create(1, "Caner", "Yücel", Gender.Male, StaffPosition.Receptionist),
            Create(2, "Melis", "Duman", Gender.Female, StaffPosition.Receptionist),
            Create(3, "Sibel", "Ateş", Gender.Female, StaffPosition.Nurse),
        ];
    }

    public static List<UserAccount> CreateUserAccounts(
        IReadOnlyList<Doctor> doctors, IReadOnlyList<ClinicStaff> staff)
    {
        UserAccount Create(string username, UserRole role, Guid? doctorId, Guid? staffId) => new()
        {
            Username = username,
            PasswordHash = PasswordHasher.Hash(SeedCredentials.DemoPassword),
            Role = role,
            DoctorId = doctorId,
            StaffId = staffId,
        };

        return
        [
            Create(SeedCredentials.AdminUsername, UserRole.Admin, null, staff[0].Id),
            Create(SeedCredentials.ReceptionUsername, UserRole.Receptionist, null, staff[1].Id),
            Create(SeedCredentials.SecondReceptionUsername, UserRole.Receptionist, null, staff[2].Id),
            Create(SeedCredentials.InternalMedicineUsername, UserRole.Doctor, doctors[0].Id, null),
            Create(SeedCredentials.CardiologyUsername, UserRole.Doctor, doctors[2].Id, null),
            Create(SeedCredentials.PhysiotherapyUsername, UserRole.Doctor, doctors[4].Id, null),
        ];
    }

    public static List<Patient> CreatePatients(IReadOnlyList<Medication> medications, Random random)
    {
        var bloodTypes = Enum.GetValues<BloodType>();
        var patients = PatientNames.Select((name, index) => new Patient
        {
            FirstName = name.First,
            LastName = name.Last,
            Gender = name.Gender,
            BirthDate = new DateOnly(name.BirthYear, (index % 12) + 1, (index * 7 % 27) + 1),
            NationalId = NationalId(100003000 + index),
            Phone = Phone(300 + index),
            BloodType = bloodTypes[random.Next(bloodTypes.Length)],
            Address = $"Örnek Mahallesi, {index + 1}. Sokak No: {random.Next(1, 90)}, Elazığ",
            EmergencyContactName = $"{PatientNames[(index + 7) % PatientNames.Length].First} {name.Last}",
            EmergencyContactPhone = Phone(500 + index),
        }).ToList();

        AssignDemoProfiles(patients, medications);
        AssignRandomProfiles(patients.Skip(4), medications, random);
        return patients;
    }

    private static void AssignDemoProfiles(IReadOnlyList<Patient> patients, IReadOnlyList<Medication> medications)
    {
        // 1: penicillin allergy.
        patients[0].AddAllergy(AllergenCodes.Penicillin, "Penisilin", AllergySeverity.Severe, "Anafilaksi öyküsü");

        // 2: asthma.
        patients[1].AddChronicCondition("J45", "Astım", new DateOnly(2012, 4, 18));
        Use(patients[1], medications, "Salbutamol 100 mcg", "Gerektiğinde 2 puf");
        Use(patients[1], medications, "Budesonid 200 mcg", "Günde 2 kez");

        // 3: atrial fibrillation on warfarin.
        patients[2].AddChronicCondition("I48", "Atriyal fibrilasyon", new DateOnly(2019, 9, 2));
        patients[2].AddChronicCondition("I10", "Hipertansiyon", new DateOnly(2010, 1, 15));
        Use(patients[2], medications, "Varfarin 5 mg", "Günde 1 kez");
        Use(patients[2], medications, "Ramipril 5 mg", "Sabah 1 tablet");

        // 4: pacemaker.
        patients[3].HasPacemaker = true;
        patients[3].AddChronicCondition("I44", "Atriyoventriküler blok (kalıcı kalp pili)", new DateOnly(2021, 6, 7));
        Use(patients[3], medications, "Asetilsalisilik asit 100 mg", "Günde 1 kez");
    }

    private static void AssignRandomProfiles(
        IEnumerable<Patient> patients, IReadOnlyList<Medication> medications, Random random)
    {
        (string Code, string Name, string Drug)[] conditions =
        [
            ("I10", "Hipertansiyon", "Amlodipin 5 mg"),
            ("E11", "Tip 2 diyabet", "Metformin 1000 mg"),
            ("E03", "Hipotiroidi", "Levotiroksin 50 mcg"),
            ("N18", "Kronik böbrek hastalığı", "Furosemid 40 mg"),
            ("K27", "Peptik ülser", "Pantoprazol 40 mg"),
        ];
        (string Code, string Name)[] allergies =
        [
            (AllergenCodes.Nsaid, "NSAİİ"),
            (AllergenCodes.Sulfonamide, "Sülfonamid"),
            (AllergenCodes.Latex, "Lateks"),
            (AllergenCodes.Pollen, "Polen"),
            (AllergenCodes.Peanut, "Yer fıstığı"),
        ];

        foreach (var patient in patients)
        {
            if (random.NextDouble() < 0.40)
            {
                var condition = conditions[random.Next(conditions.Length)];
                patient.AddChronicCondition(condition.Code, condition.Name);
                Use(patient, medications, condition.Drug, "Günde 1 kez");
            }

            if (random.NextDouble() < 0.20)
            {
                var allergy = allergies[random.Next(allergies.Length)];
                patient.AddAllergy(allergy.Code, allergy.Name, (AllergySeverity)random.Next(3));
            }
        }
    }

    private static void Use(Patient patient, IReadOnlyList<Medication> medications, string tradeName, string dosage)
        => patient.AddMedication(medications.Single(m => m.TradeName == tradeName).Id, null, dosage);

    private static string NationalId(int prefix)
        => NationalIdNumber.Complete(prefix.ToString(CultureInfo.InvariantCulture));

    private static string Phone(int sequence)
        => string.Create(CultureInfo.InvariantCulture, $"0555 000 {sequence / 100:00} {sequence % 100:00}");
}
