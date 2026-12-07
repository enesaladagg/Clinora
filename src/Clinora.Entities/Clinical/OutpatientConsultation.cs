using Clinora.Entities.Enums;
using Clinora.Entities.Exceptions;

namespace Clinora.Entities.Clinical;

/// <summary>A single-visit consultation.</summary>
public sealed class OutpatientConsultation : ClinicalRecord
{
    public DateOnly? FollowUpDate { get; set; }

    public override string RecordTypeName => "Poliklinik muayenesi";

    public override int GetProgressPercentage() => Status switch
    {
        TreatmentStatus.InProgress => 50,
        TreatmentStatus.Completed => 100,
        _ => 0,
    };

    public override IReadOnlyList<ProcessStep> GetProcessSteps()
    {
        var (registration, examination, completion) = Status switch
        {
            TreatmentStatus.Planned => (ProcessStepState.Active, ProcessStepState.Pending, ProcessStepState.Pending),
            TreatmentStatus.Completed => (ProcessStepState.Completed, ProcessStepState.Completed, ProcessStepState.Completed),
            TreatmentStatus.Cancelled => (ProcessStepState.Skipped, ProcessStepState.Skipped, ProcessStepState.Skipped),
            _ => (ProcessStepState.Completed, ProcessStepState.Active, ProcessStepState.Pending),
        };

        return
        [
            new ProcessStep("Kayıt", null, registration),
            new ProcessStep("Muayene", null, examination),
            new ProcessStep("Tamamlandı", null, completion),
        ];
    }

    protected override void EnsureCanComplete()
    {
        if (string.IsNullOrWhiteSpace(DiagnosisCode))
        {
            throw new DomainException("Muayeneyi tamamlamak için tanı kodu girilmelidir.");
        }

        if (ExaminationFindings is null)
        {
            throw new DomainException("Muayeneyi tamamlamak için muayene bulguları girilmelidir.");
        }
    }
}
