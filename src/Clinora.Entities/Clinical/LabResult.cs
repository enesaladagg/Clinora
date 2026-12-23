using Clinora.Entities.Common;
using Clinora.Entities.Enums;
using Clinora.Entities.Exceptions;

namespace Clinora.Entities.Clinical;

/// <summary>One requested test and its value.</summary>
public sealed class LabResult : BaseEntity
{
    public const decimal MaxValue = 99_999m;

    public Guid LabOrderId { get; private set; }

    public LabOrder? LabOrder { get; private set; }

    public string TestCode { get; private set; } = string.Empty;

    public string TestName { get; private set; } = string.Empty;

    public string Unit { get; private set; } = string.Empty;

    public decimal? Value { get; private set; }

    /// <summary>Copied when ordering: a later change of the limits must not rewrite old findings.</summary>
    public decimal? ReferenceLow { get; private set; }

    public decimal? ReferenceHigh { get; private set; }

    /// <summary>Null while the value is missing.</summary>
    public LabFlag? Flag => FlagOf(Value, ReferenceLow, ReferenceHigh);

    /// <summary>The limits themselves are still normal.</summary>
    public static LabFlag? FlagOf(decimal? value, decimal? low, decimal? high) => value switch
    {
        null => null,
        _ when value < low => LabFlag.Low,
        _ when value > high => LabFlag.High,
        _ => LabFlag.Normal,
    };

    internal static LabResult For(LabOrder order, LabTest test, Gender gender)
    {
        var range = test.RangeFor(gender);
        return new LabResult
        {
            LabOrderId = order.Id,
            TestCode = test.Code,
            TestName = test.Name,
            Unit = test.Unit,
            ReferenceLow = range.Low,
            ReferenceHigh = range.High,
        };
    }

    internal void SetValue(decimal? value)
    {
        if (value is < 0 or > MaxValue)
        {
            throw new DomainException($"{TestName} sonucu 0 ile {MaxValue:0} arasında olmalıdır.");
        }

        Value = value is { } number ? decimal.Round(number, 2) : null;
    }
}
