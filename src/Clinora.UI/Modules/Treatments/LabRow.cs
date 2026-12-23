using Clinora.Business.Dtos;
using Clinora.Entities.Clinical;
using Clinora.Entities.Common;
using Clinora.Entities.Enums;

namespace Clinora.UI.Modules.Treatments;

/// <summary>A laboratory line as the lists show it; only the value can be typed.</summary>
public class LabRow(LabResultDto line)
{
    public Guid Id => line.Id;

    public Guid OrderId => line.OrderId;

    public DateTime OrderedAt => line.OrderedAt;

    public string TestCode => line.TestCode;

    public string TestName => line.TestName;

    public string Unit => line.Unit;

    public string DoctorName => line.DoctorName;

    public decimal? Low => line.ReferenceLow;

    public decimal? High => line.ReferenceHigh;

    public string Range => RangeText(Low, High);

    public decimal? Value { get; set; } = line.Value;

    public LabFlag? Flag => LabResult.FlagOf(Value, Low, High);

    /// <summary>What the value means; without a value, why there is none.</summary>
    public object State => Flag is { } flag ? flag : line.OrderStatus;

    public bool IsAbnormal => Flag is LabFlag.Low or LabFlag.High;

    public bool CanEnter => line.CanEnter;

    public bool CanCancel => line.CanCancel;

    public static string RangeText(decimal? low, decimal? high) => (low, high) switch
    {
        ({ } from, { } to) => $"{Number(from)} – {Number(to)}",
        (null, { } to) => $"en çok {Number(to)}",
        ({ } from, null) => $"en az {Number(from)}",
        _ => string.Empty,
    };

    public static string Number(decimal value) => value.ToString("0.##", TurkishText.Culture);
}

/// <summary>The same line in the list of all patients, where it must also say whose it is.</summary>
public sealed class LabListRow(LabListItem item) : LabRow(item.Line)
{
    public Guid TreatmentId => item.TreatmentId;

    public string PatientName => item.PatientName;

    public string ProtocolNumber => item.ProtocolNumber;

    public bool IsWaiting => item.Line.OrderStatus == LabOrderStatus.Requested && item.Line.Value is null;
}
