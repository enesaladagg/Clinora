using Clinora.Entities.Clinical;
using Clinora.Entities.Enums;
using Clinora.Entities.Exceptions;
using Clinora.Entities.People;

namespace Clinora.Tests.Domain;

public sealed class ImagingTests
{
    private static readonly DateTime Now = new(2026, 12, 23, 9, 0, 0, DateTimeKind.Utc);
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3];

    private static readonly ImagingReport Report = new(
        new DateOnly(2026, 12, 23), "Merkez", " Dr. Örnek ", null, "Doğal.", "Bulgu yok.");

    private static Patient Person(Gender gender = Gender.Male, int birthYear = 1980, bool pacemaker = false)
        => new() { Gender = gender, BirthDate = new DateOnly(birthYear, 1, 1), HasPacemaker = pacemaker };

    private static ImagingRequest Request(
        ImagingModality modality, string part = "Akciğer", ImagingSide side = ImagingSide.None, bool? pregnant = null,
        string? reason = null) => new(modality, part, side, " Zatürre var mı? ", pregnant, reason);

    private static ImagingOrder Order(ImagingRequest request, Patient? patient = null)
    {
        var visit = new OutpatientConsultation();
        visit.Start(Now);
        return visit.OrderImaging(request, patient ?? Person(), Now);
    }

    [Fact]
    public void A_pacemaker_and_magnetic_resonance_need_a_written_reason()
    {
        var patient = Person(pacemaker: true);
        var error = Assert.Throws<DomainException>(() => Order(Request(ImagingModality.Mri, "Beyin"), patient));
        Assert.Contains("kalp pili", error.Message, StringComparison.Ordinal);
        Assert.Throws<DomainException>(() => Order(Request(ImagingModality.Mri, "Beyin", reason: "  "), patient));

        Assert.Equal("Pil MR uyumlu.", Order(Request(ImagingModality.Mri, "Beyin", reason: " Pil MR uyumlu. "), patient).RiskReason);
        // Without a danger there is nothing to justify.
        Assert.Null(Order(Request(ImagingModality.XRay, reason: "Gereksiz"), patient).RiskReason);
        Assert.Null(Order(Request(ImagingModality.Mri, "Beyin")).RiskReason);
    }

    [Theory]
    [InlineData(ImagingModality.XRay, Gender.Female, 1996, true)]
    [InlineData(ImagingModality.Ct, Gender.Female, 1996, true)]
    [InlineData(ImagingModality.Ultrasound, Gender.Female, 1996, false)]
    [InlineData(ImagingModality.Mri, Gender.Female, 1996, false)]
    [InlineData(ImagingModality.XRay, Gender.Male, 1996, false)]
    [InlineData(ImagingModality.XRay, Gender.Female, 2014, true)]
    [InlineData(ImagingModality.XRay, Gender.Female, 2015, false)]
    [InlineData(ImagingModality.XRay, Gender.Female, 1971, true)]
    [InlineData(ImagingModality.XRay, Gender.Female, 1970, false)]
    public void A_possible_pregnancy_is_asked_about_only_where_it_matters(
        ImagingModality modality, Gender gender, int birthYear, bool asked)
        => Assert.Equal(asked, ImagingSafety.AsksForPregnancy(
            modality, gender, new DateOnly(birthYear, 1, 1), new DateOnly(2026, 12, 23)));

    [Fact]
    public void Radiation_during_a_possible_pregnancy_needs_an_answer_and_a_reason()
    {
        var woman = Person(Gender.Female, 1996);
        Assert.Throws<DomainException>(() => Order(Request(ImagingModality.XRay), woman));
        Assert.Throws<DomainException>(() => Order(Request(ImagingModality.XRay, pregnant: true), woman));

        Assert.False(Order(Request(ImagingModality.XRay, pregnant: false), woman).MayBePregnant);
        Assert.Equal("Acil", Order(Request(ImagingModality.Ct, pregnant: true, reason: "Acil"), woman).RiskReason);
        // An answer that was not asked for is not kept.
        Assert.Null(Order(Request(ImagingModality.XRay, pregnant: true)).MayBePregnant);
    }

    [Theory]
    [InlineData("Diz")]
    [InlineData(" diz ")]
    [InlineData("AYAK BİLEĞİ")]
    public void A_paired_region_needs_a_side(string part)
    {
        Assert.Throws<DomainException>(() => Order(Request(ImagingModality.XRay, part)));
        Assert.Equal(part.Trim(), Order(Request(ImagingModality.XRay, part, ImagingSide.Right)).BodyPart);
    }

    [Fact]
    public void An_order_belongs_to_a_running_visit_and_ends_with_a_report_or_a_cancellation()
    {
        Assert.Throws<InvalidStateTransitionException>(
            () => new OutpatientConsultation().OrderImaging(Request(ImagingModality.XRay), Person(), Now));

        var order = Order(Request(ImagingModality.XRay));
        Assert.Equal("Zatürre var mı?", order.Question);
        Assert.Throws<DomainException>(() => order.Report(Report with { PerformedOn = new DateOnly(2026, 12, 24) }, Now));
        order.Report(Report, Now);
        Assert.Equal((ImagingStatus.Reported, "Dr. Örnek"), (order.Status, order.ReportedBy!));
        order.Report(Report with { Conclusion = "Düzeltildi." }, Now.AddHours(1));
        Assert.Equal("Düzeltildi.", order.Conclusion);
        Assert.Throws<InvalidStateTransitionException>(order.Cancel);

        var other = Order(Request(ImagingModality.XRay));
        other.Cancel();
        Assert.Throws<InvalidStateTransitionException>(() => other.Report(Report, Now));
    }

    [Fact]
    public void Only_real_pictures_of_a_sensible_size_and_number_are_accepted()
    {
        var order = Order(Request(ImagingModality.XRay));
        Assert.Throws<DomainException>(() => order.AddImage("virus.png", "MZ program"u8.ToArray()));
        var large = new byte[ImagingImage.MaxBytes + 1];
        Png.CopyTo(large, 0);
        Assert.Throws<DomainException>(() => order.AddImage("buyuk.png", large));
        Assert.Equal(0, order.ImageCount);

        for (var i = 0; i < ImagingOrder.MaxImages; i++)
        {
            order.AddImage($"{i}.png", Png);
        }

        Assert.Throws<DomainException>(() => order.AddImage("fazla.png", Png));
        order.DetachImage(order.Images.First().Id);
        Assert.Equal(ImagingOrder.MaxImages - 1, order.ImageCount);
        Assert.Throws<DomainException>(() => order.DetachImage(Guid.NewGuid()));
        Assert.True(ImagingImage.IsPicture([0xFF, 0xD8, 0xFF, 0xE0]));
    }
}
