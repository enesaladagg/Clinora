using System.Security.Cryptography;
using System.Text;
using Clinora.DataAccess.Context;
using Clinora.Entities.Clinical;
using Clinora.Entities.Enums;
using Clinora.Entities.Json;
using Clinora.Entities.Medical;
using Clinora.Entities.Organization;
using Clinora.Entities.People;
using Clinora.Entities.Scheduling;

namespace Clinora.DataAccess.Seed;

/// <summary>Generates therapy plans, appointments, consultations and sample AI reports.</summary>
internal sealed class SeedActivityGenerator
{
    private const int PastDays = 60;
    private const int FutureDays = 14;
    private const int MaxConsultations = 60;
    private const int OpenConsultations = 3;
    private const int CancelledEvery = 15;
    private const string LeftEarly = "Hasta muayene tamamlanmadan ayrıldı.";

    private readonly ClinicDbContext _context;
    private readonly IReadOnlyList<Department> _departments;
    private readonly IReadOnlyList<Doctor> _doctors;
    private readonly IReadOnlyList<Patient> _patients;
    private readonly IReadOnlyList<Medication> _medications;
    private readonly Random _random;
    private readonly DateTime _now;
    private readonly DateOnly _today;
    private readonly SeedSlotBook _slots;
    private readonly SeedLaboratory _laboratory;
    private readonly SeedImaging _imaging;
    private readonly List<Appointment> _consultationCandidates = [];

    public SeedActivityGenerator(
        ClinicDbContext context,
        IReadOnlyList<Department> departments,
        IReadOnlyList<Doctor> doctors,
        IReadOnlyList<Patient> patients,
        IReadOnlyList<Medication> medications,
        Random random,
        DateTime now,
        DateOnly today)
    {
        _context = context;
        _departments = departments;
        _doctors = doctors;
        _patients = patients;
        _medications = medications;
        _random = random;
        _now = now;
        _today = today;
        _slots = new SeedSlotBook(random);
        _laboratory = new SeedLaboratory(now);
        _imaging = new SeedImaging(now);
    }

    public void Generate()
    {
        CreateTherapyPlans();
        CreateAppointments();
        CreateConsultations();
        CreateSampleAiReports();
    }

    private Department DepartmentOf(Doctor doctor) => _departments.Single(d => d.Id == doctor.DepartmentId);

    private void CreateTherapyPlans()
    {
        // (target status, patient index, doctor index, first session offset in days)
        (TreatmentStatus Status, int Patient, int Doctor, int Offset)[] plans =
        [
            (TreatmentStatus.Completed, 5, 4, -50),
            (TreatmentStatus.Completed, 6, 5, -45),
            (TreatmentStatus.Completed, 7, 6, -40),
            (TreatmentStatus.InProgress, 3, 4, -12),
            (TreatmentStatus.InProgress, 8, 4, -9),
            (TreatmentStatus.InProgress, 9, 5, -14),
            (TreatmentStatus.InProgress, 10, 5, -5),
            (TreatmentStatus.InProgress, 11, 6, -8),
            (TreatmentStatus.InProgress, 12, 6, -3),
            (TreatmentStatus.Suspended, 13, 4, -30),
            (TreatmentStatus.Planned, 14, 5, 3),
            (TreatmentStatus.Cancelled, 15, 6, -35),
        ];

        foreach (var spec in plans)
        {
            CreateTherapyPlan(spec.Status, _patients[spec.Patient], _doctors[spec.Doctor], spec.Offset);
        }
    }

    private void CreateTherapyPlan(TreatmentStatus target, Patient patient, Doctor doctor, int offsetDays)
    {
        var department = DepartmentOf(doctor);
        var isDental = department.Code == SeedCatalog.Dental;
        var date = NextWeekday(_today.AddDays(offsetDays));
        var createdAt = Earliest(_now, Entities.Common.ClinicTime.ToUtc(date, new TimeOnly(8, 30)));

        var plan = new MultiSessionTherapyPlan
        {
            PatientId = patient.Id,
            DoctorId = doctor.Id,
            DepartmentId = department.Id,
            PlannedSessionCount = isDental ? 4 : 10,
            TherapyGoal = isDental ? "Kanal tedavisinin tamamlanması" : "Ağrının azaltılması ve hareket açıklığının artırılması",
            ChiefComplaint = isDental ? "Diş ağrısı" : "Bel ve boyun ağrısı",
            DiagnosisCode = isDental ? "K04.0" : "M54.5",
            DiagnosisName = isDental ? "Pulpitis" : "Bel ağrısı",
            ExaminationFindings = SeedClinicalContent.CreateFindings(department.Code, createdAt, _random),
            CreatedAt = createdAt,
        };

        if (target != TreatmentStatus.Planned)
        {
            plan.Start(createdAt);
            if (!isDental)
            {
                _laboratory.FollowInflammation(plan, patient.Gender, createdAt);
                _imaging.BeforeTherapy(plan, patient, createdAt);
            }

        }

        // Electrotherapy is contraindicated with a pacemaker, so it is never seeded for such a patient.
        string[] procedures = isDental
            ? ["Kanal açılması", "Kanal şekillendirme", "Kanal dolgusu", "Kompozit restorasyon"]
            : patient.HasPacemaker
                ? ["Egzersiz tedavisi", "Manuel terapi", "Sıcak uygulama"]
                : ["Egzersiz tedavisi", "TENS ve sıcak uygulama", "Manuel terapi", "Ultrason tedavisi"];

        var sessionsToCreate = target switch
        {
            TreatmentStatus.Suspended => 4,
            TreatmentStatus.Cancelled => 2,
            _ => plan.PlannedSessionCount,
        };

        var painScore = 8;
        DateTime? lastPerformed = null;
        var counted = 0;
        var sequence = 0;

        while (counted < sessionsToCreate)
        {
            var slot = _slots.TryBook(doctor.Id, patient.Id, date, department.DefaultAppointmentMinutes);
            if (slot is null)
            {
                date = AddWeekdays(date, 1);
                continue;
            }

            var (start, end) = slot.Value;
            var procedure = procedures[sequence++ % procedures.Length];
            var appointment = new Appointment(
                patient.Id, doctor.Id, start, end, AppointmentType.TherapySession, procedure)
            {
                CreatedAt = createdAt,
            };
            var session = plan.ScheduleSession(start, procedure, appointment.Id);
            session.CreatedAt = createdAt;

            if (end > _now)
            {
                counted++;
            }
            else if (target == TreatmentStatus.InProgress && _random.NextDouble() < 0.10)
            {
                // A missed session does not count; the loop schedules a replacement.
                plan.MarkSessionMissed(session.Id);
                appointment.MarkNoShow();
            }
            else
            {
                painScore = Math.Max(1, painScore - _random.Next(0, 2));
                plan.CompleteSession(session.Id, end, painScore, "Seans sorunsuz tamamlandı.");
                appointment.CheckIn();
                appointment.Complete();
                lastPerformed = end;
                counted++;
            }

            _context.Add(appointment);
            date = AddWeekdays(date, 2);
        }

        switch (target)
        {
            case TreatmentStatus.Completed:
                plan.Complete(lastPerformed ?? _now);
                break;
            case TreatmentStatus.Suspended:
                plan.Suspend("Hasta şehir dışında olduğu için ara verildi.");
                break;
            case TreatmentStatus.Cancelled:
                plan.Cancel("Hasta tedaviye devam etmek istemedi.");
                break;
        }

        _context.Add(plan);
    }

    private void CreateAppointments()
    {
        for (var offset = -PastDays; offset <= FutureDays; offset++)
        {
            var date = _today.AddDays(offset);
            if (offset != 0 && IsClosed(date))
            {
                continue;
            }

            foreach (var doctor in _doctors)
            {
                var count = offset == 0
                    ? 4
                    : (_random.NextDouble() < 0.55 ? 1 : 0) + (_random.NextDouble() < 0.05 ? 1 : 0);

                for (var i = 0; i < count; i++)
                {
                    CreateAppointment(doctor, date);
                }
            }
        }
    }

    private void CreateAppointment(Doctor doctor, DateOnly date)
    {
        var patient = _patients[_random.Next(_patients.Count)];
        var department = DepartmentOf(doctor);
        var slot = _slots.TryBook(doctor.Id, patient.Id, date, department.DefaultAppointmentMinutes);
        if (slot is null)
        {
            return;
        }

        var (start, end) = slot.Value;
        var type = _random.NextDouble() < 0.2 ? AppointmentType.FollowUp : AppointmentType.Consultation;
        var appointment = new Appointment(
            patient.Id, doctor.Id, start, end, type,
            type == AppointmentType.FollowUp ? "Kontrol muayenesi" : "Poliklinik başvurusu")
        {
            CreatedAt = Earliest(_now, start.AddDays(-3)),
        };

        var roll = _random.NextDouble();
        if (end <= _now)
        {
            if (roll < 0.82)
            {
                appointment.CheckIn();
                _consultationCandidates.Add(appointment);
            }
            else if (roll < 0.92)
            {
                appointment.Cancel("Hasta randevuyu iptal etti.");
            }
            else
            {
                appointment.MarkNoShow();
            }
        }
        else if (start <= _now)
        {
            appointment.CheckIn();
            _consultationCandidates.Add(appointment);
        }
        else if (roll < 0.35)
        {
            appointment.Confirm();
        }
        else if (roll < 0.40)
        {
            appointment.Cancel("Hasta randevuyu iptal etti.");
        }

        _context.Add(appointment);
    }

    private enum Outcome
    {
        Completed,
        Open,
        Cancelled,
    }

    private void CreateConsultations()
    {
        var recent = _consultationCandidates
            .OrderByDescending(a => a.StartAt)
            .Take(MaxConsultations)
            .ToList();

        var open = 0;
        for (var index = 0; index < recent.Count; index++)
        {
            var appointment = recent[index];
            if (open < OpenConsultations)
            {
                // The patient is in the room: the appointment is not closed either.
                CreateConsultation(appointment, Outcome.Open);
                open++;
            }
            else if (appointment.EndAt > _now)
            {
                // Has arrived and is waiting for the doctor.
            }
            else if (index % CancelledEvery == CancelledEvery - 1)
            {
                CreateConsultation(appointment, Outcome.Cancelled);
                appointment.Cancel(LeftEarly);
            }
            else
            {
                CreateConsultation(appointment, Outcome.Completed);
            }
        }

        foreach (var visited in _consultationCandidates.Where(a => a.Status == AppointmentStatus.CheckedIn && a.EndAt <= _now)
                     .Except(recent.Take(OpenConsultations)))
        {
            visited.Complete();
        }
    }

    private void CreateConsultation(Appointment appointment, Outcome outcome)
    {
        var doctor = _doctors.Single(d => d.Id == appointment.DoctorId);
        var patient = _patients.Single(p => p.Id == appointment.PatientId);
        var department = DepartmentOf(doctor);
        var cases = SeedClinicalContent.CasesFor(department.Code);
        var @case = cases[_random.Next(cases.Count)];

        var consultation = new OutpatientConsultation
        {
            PatientId = patient.Id,
            DoctorId = doctor.Id,
            DepartmentId = department.Id,
            AppointmentId = appointment.Id,
            ChiefComplaint = @case.Complaint,
            ClinicalNotes = @case.Notes,
            DiagnosisCode = @case.Icd10,
            DiagnosisName = @case.Diagnosis,
            ExaminationFindings = SeedClinicalContent.CreateFindings(department.Code, appointment.StartAt, _random),
            CreatedAt = appointment.StartAt,
        };
        consultation.Start(appointment.StartAt);

        _laboratory.OrderFor(consultation, patient.Gender, appointment, isOpen: outcome == Outcome.Open);
        _imaging.OrderFor(consultation, patient, appointment.StartAt, isOpen: outcome == Outcome.Open);

        // Prescriptions are seeded only for patients without a risk profile, so the history stays safe.
        var hasRiskProfile = patient.Allergies.Count > 0 || patient.ChronicConditions.Count > 0
            || patient.Medications.Count > 0 || patient.HasPacemaker;
        if (@case.Drugs.Count > 0 && !hasRiskProfile && outcome == Outcome.Completed)
        {
            var prescription = consultation.IssuePrescription(appointment.EndAt);
            prescription.CreatedAt = appointment.EndAt;
            foreach (var drug in @case.Drugs)
            {
                prescription.AddItem(
                    _medications.Single(m => m.TradeName == drug.Name).Id,
                    drug.Dose, drug.Frequency, drug.Days, drug.Instructions);
            }
        }

        if (outcome == Outcome.Cancelled)
        {
            consultation.Cancel(LeftEarly);
        }
        else if (outcome == Outcome.Completed)
        {
            if (_random.NextDouble() < 0.25)
            {
                consultation.FollowUpDate = _today.AddDays(_random.Next(5, 30));
            }

            consultation.Complete(appointment.EndAt);
        }

        _context.Add(consultation);
    }

    private void CreateSampleAiReports()
    {
        _context.Add(AiAnalysisReport.ForRisk(
            Source(_patients[0], "Amoksisilin 500 mg"),
            new RiskPayload
            {
                OverallSeverity = RiskSeverity.Critical,
                Summary = "Penisilin alerjisi olan hastaya amoksisilin önerildi.",
                Findings =
                [
                    new RiskFindingPayload
                    {
                        Severity = RiskSeverity.Critical,
                        Category = RiskCategory.Allergy,
                        Subject = "Amoksisilin",
                        ConflictsWith = "Penisilin alerjisi",
                        Explanation = "Amoksisilin penisilin grubundandır; anafilaksi riski vardır.",
                        Recommendation = "Reçeteden çıkarın; penisilin dışı bir alternatif değerlendirin.",
                        Source = FindingSource.RuleEngine,
                    },
                ],
            }));

        _context.Add(AiAnalysisReport.ForAnamnesis(
            Source(_patients[1], "öksürük, nefes darlığı"),
            new AnamnesisPayload
            {
                ChiefComplaint = "Öksürük ve nefes darlığı",
                ObjectiveFindings = ["SpO2 %95", "Oskültasyonda yaygın ronküs"],
                PreliminaryAssessment = "Astım alevlenmesi açısından değerlendirilmelidir.",
                RecommendedTests =
                [
                    new RecommendedTestPayload
                    {
                        Name = "Solunum fonksiyon testi",
                        Category = TestCategory.Other,
                        Rationale = "Hava yolu obstrüksiyonunun derecesini belirlemek için.",
                    },
                ],
            }));

        _context.Add(AiAnalysisReport.ForPostCare(
            Source(_patients[3], "bel ağrısı bakım talimatı"),
            new PostCarePayload
            {
                Summary = "Bel ağrısı sonrası evde bakım önerileri.",
                Instructions = ["Ağır kaldırmaktan kaçının.", "Önerilen egzersizleri günde iki kez yapın."],
                WarningSigns = ["Bacakta güç kaybı", "İdrar veya gaita kontrolünde bozulma"],
                FollowUpTimeline =
                [
                    new FollowUpStepPayload { DayOffset = 10, Action = "Kontrol muayenesi" },
                ],
            }));

        _context.Add(AiAnalysisReport.ForSummary(
            Source(_patients[0], "hasta özeti"),
            new PatientSummaryPayload
            {
                Overview = "Penisilin alerjisi kayıtlı hasta; ilaç seçiminde alerji öncelikli değerlendirilmelidir.",
                Highlights = ["Alerji: Penisilin"],
                FollowUps = ["Alerji öyküsü hastaya sorularak doğrulanmalı."],
            }));
    }

    private static AiReportSource Source(Patient patient, string input) => new(
        patient.Id,
        TreatmentId: null,
        AiProviderKind.Offline,
        AiAnalysisReport.SampleModelId,
        LatencyMs: 5,
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(input))));

    private static DateTime Earliest(DateTime first, DateTime second) => first < second ? first : second;

    private static bool IsClosed(DateOnly date)
        => date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday || date is { Month: 1, Day: 1 };

    private static DateOnly NextWeekday(DateOnly date)
    {
        while (IsClosed(date))
        {
            date = date.AddDays(1);
        }

        return date;
    }

    private static DateOnly AddWeekdays(DateOnly date, int count)
    {
        for (var i = 0; i < count; i++)
        {
            date = NextWeekday(date.AddDays(1));
        }

        return date;
    }
}
