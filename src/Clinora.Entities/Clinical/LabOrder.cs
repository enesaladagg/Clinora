using Clinora.Entities.Common;
using Clinora.Entities.Enums;
using Clinora.Entities.Exceptions;

namespace Clinora.Entities.Clinical;

/// <summary>Laboratory tests asked for in one go. The values usually arrive later, often after the visit.</summary>
public sealed class LabOrder : BaseEntity
{
    private readonly List<LabResult> _results = [];

    public Guid TreatmentId { get; set; }

    public ClinicalRecord? Treatment { get; set; }

    public DateTime OrderedAt { get; set; }

    /// <summary>When values were last entered or corrected.</summary>
    public DateTime? ResultedAt { get; private set; }

    public LabOrderStatus Status { get; private set; } = LabOrderStatus.Requested;

    public string? Notes { get; set; }

    /// <summary>One line per requested test; its value is empty until the laboratory reports it.</summary>
    public IReadOnlyCollection<LabResult> Results => _results;

    public void AddTest(LabTest test, Gender gender)
    {
        if (_results.Any(r => r.TestCode == test.Code))
        {
            throw new DomainException($"{test.Name} aynı istemde iki kez yer alamaz.");
        }

        _results.Add(LabResult.For(this, test, gender));
    }

    /// <summary>
    /// Enters or corrects values. Tests that are still missing keep the order open, so a laboratory
    /// report may come in parts.
    /// </summary>
    public void EnterResults(IReadOnlyDictionary<string, decimal?> values, DateTime nowUtc)
    {
        if (Status == LabOrderStatus.Cancelled)
        {
            throw new InvalidStateTransitionException("İptal edilmiş tetkik istemine sonuç girilemez.");
        }

        if (values.Values.All(v => v is null))
        {
            throw new DomainException("En az bir sonuç girin.");
        }

        foreach (var (code, value) in values)
        {
            var result = _results.FirstOrDefault(r => r.TestCode == code)
                ?? throw new DomainException($"'{code}' kodlu tetkik bu istemde yok.");
            result.SetValue(value);
        }

        ResultedAt = nowUtc;
        Status = _results.All(r => r.Value is not null) ? LabOrderStatus.Completed : LabOrderStatus.Requested;
    }

    public void Cancel()
    {
        if (Status == LabOrderStatus.Cancelled || _results.Any(r => r.Value is not null))
        {
            throw new InvalidStateTransitionException("Yalnızca sonucu girilmemiş bir tetkik istemi iptal edilebilir.");
        }

        Status = LabOrderStatus.Cancelled;
    }
}
