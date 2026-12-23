using Clinora.Business.Dtos;
using Clinora.Entities.Enums;
using Clinora.UI.Common;

namespace Clinora.UI.Modules.Treatments;

/// <summary>An imaging examination as the lists show it.</summary>
public sealed class ImagingRow(ImagingOrderDto order)
{
    public Guid Id => order.Id;

    public Guid TreatmentId => order.TreatmentId;

    public DateTime OrderedAt => order.OrderedAt;

    public string PatientName => order.PatientName;

    public string ProtocolNumber => order.ProtocolNumber;

    public string Examination => TitleOf(order);

    public string Question => order.Question;

    public ImagingStatus Status => order.Status;

    public string? Conclusion => order.Conclusion;

    /// <summary>Blank rather than zero: only a picture that exists is worth looking at.</summary>
    public int? ImageCount => order.ImageCount == 0 ? null : order.ImageCount;

    public string DoctorName => order.DoctorName;

    public bool IsReported => order.Status == ImagingStatus.Reported;

    /// <summary>A report that exists can be read by every doctor; writing it is up to the doctor of the visit.</summary>
    public bool CanOpen => IsReported || order.CanReport;

    public bool CanCancel => order.CanReport && order.Status == ImagingStatus.Requested;

    public static string TitleOf(ImagingOrderDto order)
    {
        var side = order.Side == ImagingSide.None
            ? string.Empty
            : $" ({Captions.Of(order.Side).ToLower(Entities.Common.TurkishText.Culture)})";
        return $"{Captions.Of(order.Modality)}: {order.BodyPart}{side}";
    }
}
