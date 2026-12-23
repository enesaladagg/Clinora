using Clinora.Business.Common;
using Clinora.Business.Dtos;
using Clinora.Business.Security;
using Clinora.Business.Services;
using Clinora.DataAccess.Seed;
using Clinora.Entities.Clinical;
using Clinora.Entities.Common;
using Clinora.Entities.Enums;
using Clinora.Entities.Exceptions;
using Clinora.Tests.Persistence;
using FluentValidation;

namespace Clinora.Tests.Business;

public sealed class ImagingFlowTests : IClassFixture<BusinessFixture>
{
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3];

    private readonly BusinessFixture _app;

    public ImagingFlowTests(BusinessFixture app) => _app = app;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private IImagingService Imaging => _app.Get<IImagingService>();

    private Task SignInAsync(string username)
        => _app.Get<IAuthenticationService>().SignInAsync(username, PostgresFixture.DemoPassword, Ct);

    private async Task<Guid> VisitAsync(string patient)
        => await _app.Get<ITreatmentService>().OpenWalkInConsultationAsync(
            (await _app.Get<IPatientService>().SearchAsync(patient, cancellationToken: Ct))[0].Id, Ct);

    private Task<Guid> OrderAsync(Guid visit, ImagingModality modality = ImagingModality.Ultrasound, string? reason = null)
        => Imaging.OrderAsync(
            new ImagingOrderRequest
            {
                TreatmentId = visit, Modality = modality, BodyPart = "Beyin", Question = "Bulgu var mı?", RiskReason = reason,
            },
            Ct);

    private static ImagingReportModel Report(Guid order, uint version, params string[] pictures) => new()
    {
        OrderId = order,
        PerformedOn = ClinicTime.Today(TimeProvider.System),
        ReportedBy = "Dr. Örnek",
        Findings = "Gizli bulgu metni.",
        Conclusion = "Bulgu yok.",
        NewImages = pictures.Select(p => new NewImage(p, Png)).ToList(),
        Version = version,
    };

    [Fact]
    public async Task A_report_is_written_with_its_pictures_and_corrected_later()
    {
        await SignInAsync(SeedCredentials.InternalMedicineUsername);
        var visit = await VisitAsync("Mehmet Kaya");
        var order = await OrderAsync(visit);
        var waiting = await Imaging.GetAsync(order, Ct);
        Assert.Equal((ImagingStatus.Requested, 0), (waiting.Order.Status, waiting.Images.Count));

        await Imaging.ReportAsync(Report(order, waiting.Version, "zor.png", "iki.png"), Ct);
        var first = await Imaging.GetAsync(order, Ct);
        Assert.Equal((ImagingStatus.Reported, 2), (first.Order.Status, first.Order.ImageCount));
        Assert.Equal(["zor.png", "iki.png"], first.Images.Select(i => i.FileName));
        Assert.Equal(Png, first.Images[0].Content);
        Assert.NotEmpty(first.Document.DepartmentName);

        // Somebody who still sees the old state must not overwrite the report.
        await Assert.ThrowsAsync<ConcurrencyConflictException>(() => Imaging.ReportAsync(Report(order, waiting.Version), Ct));

        var correction = Report(order, first.Version, "alt.png");
        correction.RemovedImages = [first.Images[0].Id];
        await Imaging.ReportAsync(correction, Ct);
        var second = await Imaging.GetAsync(order, Ct);
        Assert.Equal(["iki.png", "alt.png"], second.Images.Select(i => i.FileName));
        Assert.Equal(2, second.Order.ImageCount);
        await Assert.ThrowsAsync<InvalidStateTransitionException>(() => Imaging.CancelAsync(order, Ct));

        // A file that only pretends to be a picture leaves everything as it was.
        var forged = Report(order, second.Version);
        forged.NewImages = [new NewImage("sahte.png", "MZ"u8.ToArray())];
        await Assert.ThrowsAsync<DomainException>(() => Imaging.ReportAsync(forged, Ct));
        Assert.Equal(2, (await Imaging.GetAsync(order, Ct)).Images.Count);

        // The administrator sees that a report was changed, but never what it says.
        await SignInAsync(SeedCredentials.AdminUsername);
        var today = ClinicTime.Today(TimeProvider.System);
        var log = await _app.Get<IAuditService>().ListAsync(today.AddDays(-1), today.AddDays(1), Ct);
        var change = log.First(l => l.Subject == nameof(ImagingOrder) && l.Action == AuditAction.Updated);
        Assert.Contains(nameof(ImagingOrder.Status), log.Where(l => l.SubjectId == order).Select(l => l.Detail).Aggregate((a, b) => a + b), StringComparison.Ordinal);
        Assert.DoesNotContain("Gizli", change.Detail, StringComparison.Ordinal);
        Assert.Contains("Mehmet Kaya", change.SubjectName, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_pacemaker_stops_the_order_until_a_reason_is_written()
    {
        await SignInAsync(SeedCredentials.InternalMedicineUsername);
        var visit = await VisitAsync("Ali Çelik");
        await Assert.ThrowsAsync<DomainException>(() => OrderAsync(visit, ImagingModality.Mri));
        var order = await OrderAsync(visit, ImagingModality.Mri, "Pil MR uyumlu.");
        Assert.Equal("Pil MR uyumlu.", (await Imaging.GetAsync(order, Ct)).RiskReason);

        await Imaging.CancelAsync(order, Ct);
        var line = (await Imaging.ListForPatientOfAsync(visit, Ct)).Single(o => o.Id == order);
        Assert.Equal((ImagingStatus.Cancelled, false), (line.Status, line.CanReport));
    }

    [Fact]
    public async Task Only_the_doctor_of_the_record_writes_and_only_doctors_read()
    {
        await SignInAsync(SeedCredentials.InternalMedicineUsername);
        var visit = await VisitAsync("Mustafa Yıldız");
        var order = await OrderAsync(visit);
        var version = (await Imaging.GetAsync(order, Ct)).Version;

        await SignInAsync(SeedCredentials.PhysiotherapyUsername);
        Assert.False((await Imaging.GetAsync(order, Ct)).Order.CanReport);
        Assert.False(Assert.Single(await Imaging.ListAsync(cancellationToken: Ct), o => o.Id == order).CanReport);
        Assert.DoesNotContain(
            await Imaging.ListAsync(_app.Get<IUserSessionContext>().Current!.DoctorId, Ct), o => o.Id == order);
        await Assert.ThrowsAsync<AccessDeniedException>(() => OrderAsync(visit));
        await Assert.ThrowsAsync<AccessDeniedException>(() => Imaging.ReportAsync(Report(order, version), Ct));
        await Assert.ThrowsAsync<AccessDeniedException>(() => Imaging.CancelAsync(order, Ct));

        foreach (var username in new[] { SeedCredentials.AdminUsername, SeedCredentials.ReceptionUsername })
        {
            await SignInAsync(username);
            await Assert.ThrowsAsync<AccessDeniedException>(() => Imaging.GetAsync(order, Ct));
            await Assert.ThrowsAsync<AccessDeniedException>(() => Imaging.ListAsync(cancellationToken: Ct));
            await Assert.ThrowsAsync<AccessDeniedException>(() => Imaging.ListForPatientOfAsync(visit, Ct));
        }
    }

    [Fact]
    public async Task Incomplete_forms_are_refused_before_the_database_is_asked()
    {
        await SignInAsync(SeedCredentials.InternalMedicineUsername);
        var order = await Assert.ThrowsAsync<ValidationException>(
            () => Imaging.OrderAsync(new ImagingOrderRequest { TreatmentId = Guid.NewGuid(), Modality = (ImagingModality)(-1) }, Ct));
        Assert.Equal(3, order.Errors.Count());
        var report = await Assert.ThrowsAsync<ValidationException>(
            () => Imaging.ReportAsync(new ImagingReportModel { OrderId = Guid.NewGuid() }, Ct));
        Assert.Equal(4, report.Errors.Count());
    }
}
