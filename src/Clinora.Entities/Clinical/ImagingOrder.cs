using Clinora.Entities.Common;
using Clinora.Entities.Enums;
using Clinora.Entities.Exceptions;
using Clinora.Entities.People;

namespace Clinora.Entities.Clinical;

/// <summary>What is to be examined, how, and which question the pictures should answer.</summary>
public sealed record ImagingRequest(
    ImagingModality Modality, string BodyPart, ImagingSide Side, string Question, bool? MayBePregnant, string? RiskReason);

/// <summary>The written report of the person who read the pictures.</summary>
public sealed record ImagingReport(
    DateOnly PerformedOn, string? Facility, string ReportedBy, string? Technique, string Findings, string Conclusion);

/// <summary>An X-ray, ultrasound, MRI or CT asked for during a visit, later completed by its report and pictures.</summary>
public sealed class ImagingOrder : BaseEntity
{
    public const int MaxImages = 6;

    private readonly List<ImagingImage> _images = [];

    public Guid TreatmentId { get; private set; }

    public ClinicalRecord? Treatment { get; private set; }

    public DateTime OrderedAt { get; private set; }

    public ImagingModality Modality { get; private set; }

    public string BodyPart { get; private set; } = string.Empty;

    public ImagingSide Side { get; private set; }

    public string Question { get; private set; } = string.Empty;

    /// <summary>Null when the question does not apply to the patient or the method.</summary>
    public bool? MayBePregnant { get; private set; }

    /// <summary>Why the examination was asked for although a warning speaks against it.</summary>
    public string? RiskReason { get; private set; }

    public ImagingStatus Status { get; private set; } = ImagingStatus.Requested;

    public DateTime? ReportedAt { get; private set; }

    public DateOnly? PerformedOn { get; private set; }

    public string? Facility { get; private set; }

    public string? ReportedBy { get; private set; }

    public string? Technique { get; private set; }

    public string? Findings { get; private set; }

    public string? Conclusion { get; private set; }

    /// <summary>Kept here so that lists need not read the pictures themselves.</summary>
    public int ImageCount { get; private set; }

    public IReadOnlyCollection<ImagingImage> Images => _images;

    internal static ImagingOrder Create(Guid treatmentId, ImagingRequest request, Patient patient, DateTime nowUtc)
    {
        if (request.Side == ImagingSide.None && ImagingBodyParts.NeedsSide(request.BodyPart))
        {
            throw new DomainException("Bu bölge için tarafı seçin: sağ, sol veya iki taraf.");
        }

        var asks = ImagingSafety.AsksForPregnancy(request.Modality, patient, ClinicTime.DateOf(nowUtc));
        if (asks && request.MayBePregnant is null)
        {
            throw new DomainException("Işın içeren çekimden önce gebelik olasılığını belirtin.");
        }

        var pregnant = asks ? request.MayBePregnant : null;
        var warnings = ImagingSafety.WarningsFor(request.Modality, patient.HasPacemaker, pregnant == true);
        if (warnings.Count > 0 && string.IsNullOrWhiteSpace(request.RiskReason))
        {
            throw new DomainException($"{warnings[0]} Yine de istenecekse gerekçe yazın.");
        }

        return new ImagingOrder
        {
            TreatmentId = treatmentId,
            OrderedAt = nowUtc,
            Modality = request.Modality,
            BodyPart = request.BodyPart.Trim(),
            Side = request.Side,
            Question = request.Question.Trim(),
            MayBePregnant = pregnant,
            RiskReason = warnings.Count > 0 ? request.RiskReason!.Trim() : null,
        };
    }

    /// <summary>Writes or corrects the report.</summary>
    public void Report(ImagingReport report, DateTime nowUtc)
    {
        if (Status == ImagingStatus.Cancelled)
        {
            throw new InvalidStateTransitionException("İptal edilmiş görüntüleme istemine rapor yazılamaz.");
        }

        if (report.PerformedOn > ClinicTime.DateOf(nowUtc))
        {
            throw new DomainException("Çekim tarihi gelecekte olamaz.");
        }

        PerformedOn = report.PerformedOn;
        Facility = report.Facility;
        ReportedBy = report.ReportedBy.Trim();
        Technique = report.Technique;
        Findings = report.Findings.Trim();
        Conclusion = report.Conclusion.Trim();
        ReportedAt = nowUtc;
        Status = ImagingStatus.Reported;
    }

    public ImagingImage AddImage(string fileName, byte[] content)
    {
        if (ImageCount >= MaxImages)
        {
            throw new DomainException($"Bir çekime en fazla {MaxImages} görüntü eklenebilir.");
        }

        var last = _images.Select(i => i.Position).DefaultIfEmpty().Max();
        var image = ImagingImage.For(this, last + 1, fileName, content);
        _images.Add(image);
        ImageCount++;
        return image;
    }

    /// <summary>Takes the picture out of the count; the caller removes the row itself.</summary>
    public ImagingImage DetachImage(Guid imageId)
    {
        var image = _images.FirstOrDefault(i => i.Id == imageId && !i.IsDeleted)
            ?? throw new DomainException("Görüntü bu çekimde bulunamadı.");
        ImageCount--;
        return image;
    }

    public void Cancel()
    {
        if (Status != ImagingStatus.Requested)
        {
            throw new InvalidStateTransitionException("Yalnızca raporu yazılmamış bir görüntüleme istemi iptal edilebilir.");
        }

        Status = ImagingStatus.Cancelled;
    }
}
