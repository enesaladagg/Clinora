using Clinora.Business.Common;
using Clinora.Business.Dtos;
using Clinora.Business.Security;
using Clinora.DataAccess.UnitOfWork;
using Clinora.Entities.Common;
using Clinora.Entities.Exceptions;
using Clinora.Entities.Medical;
using Clinora.Entities.People;
using FluentValidation;

namespace Clinora.Business.Services;

public interface IPatientService
{
    Task<IReadOnlyList<PatientListItem>> SearchAsync(
        string? term, int skip = 0, int take = 200, CancellationToken cancellationToken = default);

    Task<PatientEditModel> GetAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Guid> SaveAsync(PatientEditModel model, CancellationToken cancellationToken = default);

    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);

    Task<PatientHistory> GetHistoryAsync(Guid patientId, CancellationToken cancellationToken = default);
}

public interface IMedicationService
{
    Task<IReadOnlyList<MedicationDto>> ListAsync(CancellationToken cancellationToken = default);
}

internal sealed class PatientService : IPatientService
{
    private const int MaxPageSize = 500;

    private readonly AuditService _audit;
    private readonly IUnitOfWorkFactory _unitOfWork;
    private readonly IUserSessionContext _session;
    private readonly IValidator<PatientEditModel> _validator;
    private readonly TimeProvider _timeProvider;

    public PatientService(
        IUnitOfWorkFactory unitOfWork,
        AuditService audit,
        IUserSessionContext session,
        IValidator<PatientEditModel> validator,
        TimeProvider timeProvider)
    {
        _audit = audit;
        _unitOfWork = unitOfWork;
        _session = session;
        _validator = validator;
        _timeProvider = timeProvider;
    }

    public async Task<IReadOnlyList<PatientListItem>> SearchAsync(
        string? term, int skip = 0, int take = 200, CancellationToken cancellationToken = default)
    {
        _session.Demand(Permission.ViewPatients);
        await using var work = await _unitOfWork.CreateAsync(cancellationToken);
        var patients = await work.Patients.SearchAsync(
            term, Math.Max(0, skip), Math.Clamp(take, 1, MaxPageSize), cancellationToken);

        var today = ClinicTime.Today(_timeProvider);
        return patients
            .Select(p => new PatientListItem(
                p.Id, p.ProtocolNumber, p.FullName, p.NationalId, p.BirthDate, p.GetAge(today), p.Gender, p.Phone))
            .ToList();
    }

    public async Task<PatientEditModel> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        _session.Demand(Permission.ViewPatients);
        await using var work = await _unitOfWork.CreateAsync(cancellationToken);
        var patient = await work.Patients.GetWithMedicalProfileAsync(id, cancellationToken)
            ?? throw new EntityNotFoundException();

        var model = new PatientEditModel
        {
            ProtocolNumber = patient.ProtocolNumber,
            BloodType = patient.BloodType,
            HasPacemaker = patient.HasPacemaker,
            Address = patient.Address,
            EmergencyContactName = patient.EmergencyContactName,
            EmergencyContactPhone = patient.EmergencyContactPhone,
            Allergies = patient.Allergies.Select(a => new AllergyModel
            {
                AllergenCode = a.AllergenCode,
                AllergenName = a.AllergenName,
                Severity = a.Severity,
                Reaction = a.Reaction,
            }).ToList(),
            ChronicConditions = patient.ChronicConditions.Select(c => new ChronicConditionModel
            {
                Icd10Code = c.Icd10Code,
                Name = c.Name,
                DiagnosedOn = c.DiagnosedOn,
            }).ToList(),
            Medications = patient.Medications.Select(m => new CurrentMedicationModel
            {
                Id = m.Id,
                MedicationId = m.MedicationId,
                FreeTextName = m.FreeTextName,
                Dosage = m.Dosage,
                StartDate = m.StartDate,
                EndDate = m.EndDate,
            }).ToList(),
        };
        PersonMapping.Fill(patient, model);

        // The medical profile is clinical data and stays hidden from reception.
        if (!_session.Has(Permission.ViewClinical))
        {
            model.Allergies = [];
            model.ChronicConditions = [];
            model.Medications = [];
            model.HasPacemaker = false;
        }

        await _audit.ViewedAsync(nameof(Patient), patient.Id, cancellationToken);

        return model;
    }

    public async Task<Guid> SaveAsync(PatientEditModel model, CancellationToken cancellationToken = default)
    {
        _session.Demand(model.Id is null ? Permission.RegisterPatients : Permission.EditPatients);
        await _validator.ValidateAndThrowAsync(model, cancellationToken);

        await using var work = await _unitOfWork.CreateAsync(cancellationToken);
        if (await work.Patients.NationalIdExistsAsync(model.NationalId, model.Id, cancellationToken))
        {
            throw new DomainException("Bu T.C. kimlik numarasıyla kayıtlı bir hasta var.");
        }

        Patient patient;
        if (model.Id is { } id)
        {
            patient = await work.Patients.GetWithMedicalProfileAsync(id, cancellationToken)
                ?? throw new EntityNotFoundException();
            work.Patients.SetExpectedVersion(patient, model.Version);
        }
        else
        {
            patient = new Patient();
            work.Patients.Add(patient);
        }

        PersonMapping.Apply(model, patient);
        patient.BloodType = model.BloodType;
        patient.Address = PersonMapping.Blank(model.Address);
        patient.EmergencyContactName = PersonMapping.Blank(model.EmergencyContactName);
        patient.EmergencyContactPhone = PersonMapping.Blank(model.EmergencyContactPhone);

        // Only who may treat patients may change what the risk rules rely on.
        if (_session.Has(Permission.EditClinical))
        {
            patient.HasPacemaker = model.HasPacemaker;
            SyncAllergies(work, patient, model.Allergies);
            SyncConditions(work, patient, model.ChronicConditions);
            SyncMedications(work, patient, model.Medications);
        }

        await work.CommitAsync(cancellationToken);
        return patient.Id;
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        _session.Demand(Permission.RegisterPatients);
        await using var work = await _unitOfWork.CreateAsync(cancellationToken);
        var patient = await work.Patients.GetWithMedicalProfileAsync(id, cancellationToken)
            ?? throw new EntityNotFoundException();

        // Medical records must be retained, so only a patient without history can be removed.
        if (await work.Appointments.AnyAsync(a => a.PatientId == id, cancellationToken)
            || await work.ClinicalRecords.AnyAsync(r => r.PatientId == id, cancellationToken))
        {
            throw new DomainException("Randevusu veya tıbbi kaydı olan hasta silinemez.");
        }

        foreach (var allergy in patient.Allergies)
        {
            work.Repository<PatientAllergy>().Remove(allergy);
        }

        foreach (var condition in patient.ChronicConditions)
        {
            work.Repository<PatientChronicCondition>().Remove(condition);
        }

        foreach (var medication in patient.Medications)
        {
            work.Repository<PatientMedication>().Remove(medication);
        }

        work.Patients.Remove(patient);
        await work.CommitAsync(cancellationToken);
    }

    public async Task<PatientHistory> GetHistoryAsync(Guid patientId, CancellationToken cancellationToken = default)
    {
        _session.Demand(Permission.ViewPatients);
        await using var work = await _unitOfWork.CreateAsync(cancellationToken);

        var appointments = await work.Appointments.ListWithAsync(
            a => a.PatientId == patientId, cancellationToken, a => a.Doctor);
        var rows = appointments
            .OrderByDescending(a => a.StartAt)
            .Select(a => new PatientAppointmentRow(
                a.Id, a.StartAt, a.Doctor!.DisplayName, a.Type, a.Status, a.Reason))
            .ToList();

        if (!_session.Has(Permission.ViewClinical))
        {
            return new PatientHistory(rows, []);
        }

        var records = await work.ClinicalRecords.ListByPatientAsync(patientId, cancellationToken);
        var treatments = records
            .Select(r => new PatientTreatmentRow(
                r.Id, r.CreatedAt, r.RecordTypeName, r.Doctor!.DisplayName, r.Department!.Name,
                r.DiagnosisName, r.Status, r.GetProgressPercentage()))
            .ToList();

        await _audit.ViewedAsync(nameof(Patient), patientId, cancellationToken);
        return new PatientHistory(rows, treatments);
    }

    private static void SyncAllergies(IUnitOfWork work, Patient patient, List<AllergyModel> models)
    {
        // Matched by allergen code, so a row is never deleted and re-inserted under the unique index.
        var existing = patient.Allergies.ToDictionary(a => a.AllergenCode);
        foreach (var model in models)
        {
            if (existing.Remove(model.AllergenCode, out var allergy))
            {
                allergy.AllergenName = model.AllergenName;
                allergy.Severity = model.Severity;
                allergy.Reaction = PersonMapping.Blank(model.Reaction);
            }
            else
            {
                patient.AddAllergy(
                    model.AllergenCode, model.AllergenName, model.Severity, PersonMapping.Blank(model.Reaction));
            }
        }

        foreach (var removed in existing.Values)
        {
            work.Repository<PatientAllergy>().Remove(removed);
        }
    }

    private static void SyncConditions(IUnitOfWork work, Patient patient, List<ChronicConditionModel> models)
    {
        var existing = patient.ChronicConditions.ToDictionary(c => c.Icd10Code);
        foreach (var model in models)
        {
            if (existing.Remove(model.Icd10Code, out var condition))
            {
                condition.Name = model.Name;
                condition.DiagnosedOn = model.DiagnosedOn;
            }
            else
            {
                patient.AddChronicCondition(model.Icd10Code, model.Name, model.DiagnosedOn);
            }
        }

        foreach (var removed in existing.Values)
        {
            work.Repository<PatientChronicCondition>().Remove(removed);
        }
    }

    private static void SyncMedications(IUnitOfWork work, Patient patient, List<CurrentMedicationModel> models)
    {
        var existing = patient.Medications.ToDictionary(m => m.Id);
        foreach (var model in models)
        {
            PatientMedication medication;
            if (model.Id is { } id && existing.Remove(id, out var found))
            {
                medication = found;
                // Only the key is assigned: clearing the navigation would sever the relation again.
                medication.MedicationId = model.MedicationId;
                medication.FreeTextName = PersonMapping.Blank(model.FreeTextName);
                medication.Dosage = PersonMapping.Blank(model.Dosage);
                medication.StartDate = model.StartDate;
            }
            else
            {
                medication = patient.AddMedication(
                    model.MedicationId, PersonMapping.Blank(model.FreeTextName),
                    PersonMapping.Blank(model.Dosage), model.StartDate);
            }

            medication.EndDate = model.EndDate;
        }

        foreach (var removed in existing.Values)
        {
            work.Repository<PatientMedication>().Remove(removed);
        }
    }
}

internal sealed class MedicationService : IMedicationService
{
    private readonly IUnitOfWorkFactory _unitOfWork;
    private readonly IUserSessionContext _session;

    public MedicationService(IUnitOfWorkFactory unitOfWork, IUserSessionContext session)
    {
        _unitOfWork = unitOfWork;
        _session = session;
    }

    public async Task<IReadOnlyList<MedicationDto>> ListAsync(CancellationToken cancellationToken = default)
    {
        _session.Demand(Permission.ViewPatients);
        await using var work = await _unitOfWork.CreateAsync(cancellationToken);
        var medications = await work.Repository<Medication>().ListAsync(cancellationToken: cancellationToken);

        return medications
            .OrderBy(m => m.TradeName, StringComparer.Create(TurkishText.Culture, ignoreCase: true))
            .Select(m => new MedicationDto(m.Id, m.TradeName, m.ActiveIngredient, m.AtcCode, m.DrugClass, m.Form))
            .ToList();
    }
}
