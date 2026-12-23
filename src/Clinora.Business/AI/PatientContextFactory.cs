using Clinora.Business.AI.Contracts;
using Clinora.Business.AI.Safety;
using Clinora.Business.Common;
using Clinora.DataAccess.UnitOfWork;
using Clinora.Entities.Clinical;
using Clinora.Entities.Common;
using Clinora.Entities.Enums;
using Clinora.Entities.Medical;
using Clinora.Entities.People;

namespace Clinora.Business.AI;

/// <summary>Builds the anonymous clinical picture of a patient used by rules and providers.</summary>
internal sealed class PatientContextFactory
{
    private readonly TimeProvider _timeProvider;

    public PatientContextFactory(TimeProvider timeProvider) => _timeProvider = timeProvider;

    /// <param name="underReview">
    /// Drugs of one record that are being checked right now; their own prescription lines are not counted
    /// as other medication, otherwise every prescribed drug would be reported as a duplicate of itself.
    /// </param>
    public async Task<(Patient Patient, PatientContext Context)> CreateAsync(
        IUnitOfWork work,
        Guid patientId,
        CancellationToken cancellationToken,
        (Guid TreatmentId, IReadOnlyCollection<Guid> MedicationIds)? underReview = null)
    {
        var patient = await work.Patients.GetWithMedicalProfileAsync(patientId, cancellationToken)
            ?? throw new EntityNotFoundException();
        var today = ClinicTime.Today(_timeProvider);
        var now = _timeProvider.GetUtcNow().UtcDateTime;

        var medications = new List<MedicationContext>();
        var profile = patient.Medications.Where(m => m.EndDate is null || m.EndDate >= today).ToList();
        IReadOnlyList<Medication> catalogue = profile.Any(m => m.Medication is null)
            ? await work.Repository<Medication>().ListAsync(cancellationToken: cancellationToken)
            : [];

        foreach (var entry in profile)
        {
            medications.Add(entry.Medication is { } known
                ? ToContext(known)
                : Resolve(PatientDataMinimizer.Mask(entry.FreeTextName, patient.FullName), catalogue));
        }

        // Prescriptions that are still running count as current medication.
        var prescribed = await work.Repository<PrescriptionItem>().ListWithAsync(
            i => i.Prescription!.Treatment!.PatientId == patientId,
            cancellationToken,
            i => i.Prescription,
            i => i.Medication);
        medications.AddRange(prescribed
            .Where(i => i.Prescription!.IssuedAt.AddDays(i.DurationDays) > now)
            .Where(i => underReview is not { } review
                || i.Prescription!.TreatmentId != review.TreatmentId
                || !review.MedicationIds.Contains(i.MedicationId))
            .Select(i => ToContext(i.Medication!)));

        var context = new PatientContext(
            patient.GetAge(today),
            patient.Gender == Gender.Female ? "Kadın" : "Erkek",
            patient.Allergies
                .Select(a => new AllergyContext(
                    a.AllergenCode, PatientDataMinimizer.Mask(a.AllergenName, patient.FullName), SeverityWord(a.Severity)))
                .ToList(),
            patient.ChronicConditions
                .Select(c => new ConditionContext(c.Icd10Code, PatientDataMinimizer.Mask(c.Name, patient.FullName)))
                .ToList(),
            medications.Distinct().ToList(),
            patient.HasPacemaker);

        return (patient, context);
    }

    public static ProposedDrug ToProposed(Medication medication)
        => new(medication.TradeName, medication.ActiveIngredient, medication.AtcCode, medication.DrugClass);

    private static string SeverityWord(AllergySeverity severity) => severity switch
    {
        AllergySeverity.Severe => "ağır",
        AllergySeverity.Moderate => "orta",
        _ => "hafif",
    };

    private static MedicationContext ToContext(Medication medication)
        => new(medication.TradeName, medication.ActiveIngredient, medication.DrugClass);

    /// <summary>Classifies a free text drug when it names a catalogued ingredient.</summary>
    private static MedicationContext Resolve(string name, IReadOnlyList<Medication> catalogue)
    {
        var words = TurkishText.NormalizeForSearch(name);
        var match = catalogue.FirstOrDefault(m => words.Contains(
            TurkishText.NormalizeForSearch(m.ActiveIngredient), StringComparison.Ordinal));
        return new MedicationContext(name, match?.ActiveIngredient, match?.DrugClass);
    }
}
