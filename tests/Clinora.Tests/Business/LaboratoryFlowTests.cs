using Clinora.Business.Common;
using Clinora.Business.Dtos;
using Clinora.Business.Security;
using Clinora.Business.Services;
using Clinora.DataAccess.Seed;
using Clinora.Entities.Clinical;
using Clinora.Entities.Common;
using Clinora.Entities.Enums;
using Clinora.Entities.Exceptions;
using Clinora.Entities.Json;
using Clinora.Tests.Persistence;
using FluentValidation;

namespace Clinora.Tests.Business;

public sealed class LaboratoryFlowTests : IClassFixture<BusinessFixture>
{
    private readonly BusinessFixture _app;

    public LaboratoryFlowTests(BusinessFixture app) => _app = app;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private ILabService Laboratory => _app.Get<ILabService>();

    private Task SignInAsync(string username)
        => _app.Get<IAuthenticationService>().SignInAsync(username, PostgresFixture.DemoPassword, Ct);

    private async Task<Guid> VisitAsync(string patient)
        => await _app.Get<ITreatmentService>().OpenWalkInConsultationAsync(
            (await _app.Get<IPatientService>().SearchAsync(patient, cancellationToken: Ct))[0].Id, Ct);

    private Task<Guid> OrderAsync(Guid visit, params string[] codes)
        => Laboratory.OrderAsync(new LabOrderRequest { TreatmentId = visit, TestCodes = [.. codes] }, Ct);

    private async Task EnterAsync(Guid order, string code, decimal value, uint? version = null)
        => await Laboratory.EnterResultsAsync(
            new LabResultsModel
            {
                OrderId = order,
                Values = new() { [code] = value },
                Version = version ?? (await Laboratory.GetOrderAsync(order, Ct)).Version,
            },
            Ct);

    [Fact]
    public async Task Results_may_arrive_after_the_visit_and_are_compared_with_earlier_ones()
    {
        await SignInAsync(SeedCredentials.InternalMedicineUsername);
        var visit = await VisitAsync("Ayşe Yılmaz");
        var first = await OrderAsync(visit, LabTestCatalog.Hemoglobin, LabTestCatalog.Ferritin);
        await Assert.ThrowsAsync<DomainException>(() => Laboratory.GetReportAsync(first, Ct));
        await EnterAsync(first, LabTestCatalog.Hemoglobin, 9.8m);
        Assert.False((await Laboratory.GetReportAsync(first, Ct)).IsComplete);

        var treatments = _app.Get<ITreatmentService>();
        var detail = await treatments.GetAsync(visit, Ct);
        await treatments.SaveClinicalDataAsync(
            new ClinicalDataModel
            {
                TreatmentId = visit, DiagnosisCode = "D50.9", Version = detail.Version,
                Findings = new ExaminationFindings { Vitals = new VitalSigns { MeasuredAt = DateTime.UtcNow, Pulse = 80 } },
            },
            Ct);
        await treatments.CompleteAsync(visit, Ct);

        await EnterAsync(first, LabTestCatalog.Ferritin, 8);
        var report = await Laboratory.GetReportAsync(first, Ct);
        Assert.True(report.IsComplete);
        Assert.Equal("Ayşe Yılmaz", report.Document.PatientName);
        Assert.NotEmpty(report.Document.DepartmentName);
        Assert.NotEmpty(report.Document.DiplomaNumber);
        await Assert.ThrowsAsync<InvalidStateTransitionException>(() => OrderAsync(visit, LabTestCatalog.Crp));

        // The next visit shows the old values as well.
        var next = await VisitAsync("Ayşe Yılmaz");
        Assert.NotEqual(visit, next);
        var second = await OrderAsync(next, LabTestCatalog.Hemoglobin);
        var lines = await Laboratory.ListForPatientOfAsync(next, Ct);
        Assert.Equal(second, lines[0].OrderId);
        Assert.Null(lines[0].Flag);
        var old = lines.Where(l => l.OrderId == first).ToList();
        Assert.Equal([LabTestCatalog.Hemoglobin, LabTestCatalog.Ferritin], old.Select(l => l.TestCode));
        Assert.All(old, l => Assert.Equal(LabFlag.Low, l.Flag));
        Assert.All(old, l => Assert.Equal(LabOrderStatus.Completed, l.OrderStatus));
    }

    [Fact]
    public async Task Only_the_doctor_of_the_record_works_with_its_tests()
    {
        await SignInAsync(SeedCredentials.InternalMedicineUsername);
        var visit = await VisitAsync("Fatma Demir");
        var order = await OrderAsync(visit, LabTestCatalog.Potassium);
        Assert.True((await Laboratory.ListForPatientOfAsync(visit, Ct))[0].CanEnter);
        var mine = await Laboratory.ListAsync(_app.Get<IUserSessionContext>().Current!.DoctorId, Ct);
        Assert.Equal("Fatma Demir", Assert.Single(mine, i => i.Line.OrderId == order).PatientName);

        await SignInAsync(SeedCredentials.PhysiotherapyUsername);
        Assert.False((await Laboratory.ListForPatientOfAsync(visit, Ct))[0].CanEnter);
        Assert.DoesNotContain(
            await Laboratory.ListAsync(_app.Get<IUserSessionContext>().Current!.DoctorId, Ct), i => i.TreatmentId == visit);
        Assert.False(Assert.Single(await Laboratory.ListAsync(cancellationToken: Ct), i => i.TreatmentId == visit).Line.CanEnter);
        await Assert.ThrowsAsync<AccessDeniedException>(() => OrderAsync(visit, LabTestCatalog.Potassium));
        await Assert.ThrowsAsync<AccessDeniedException>(() => EnterAsync(order, LabTestCatalog.Potassium, 4));
        await Assert.ThrowsAsync<AccessDeniedException>(() => Laboratory.CancelOrderAsync(order, Ct));

        foreach (var username in new[] { SeedCredentials.AdminUsername, SeedCredentials.ReceptionUsername })
        {
            await SignInAsync(username);
            await Assert.ThrowsAsync<AccessDeniedException>(() => Laboratory.ListForPatientOfAsync(visit, Ct));
            await Assert.ThrowsAsync<AccessDeniedException>(() => Laboratory.GetOrderAsync(order, Ct));
            await Assert.ThrowsAsync<AccessDeniedException>(() => Laboratory.GetReportAsync(order, Ct));
            await Assert.ThrowsAsync<AccessDeniedException>(() => Laboratory.ListAsync(cancellationToken: Ct));
        }
    }

    [Fact]
    public async Task Two_windows_do_not_overwrite_each_other_and_a_used_order_stays()
    {
        await SignInAsync(SeedCredentials.InternalMedicineUsername);
        var visit = await VisitAsync("Mehmet Kaya");
        var order = await OrderAsync(visit, LabTestCatalog.Crp);
        var seen = (await Laboratory.GetOrderAsync(order, Ct)).Version;

        await EnterAsync(order, LabTestCatalog.Crp, 12, seen);
        await Assert.ThrowsAsync<ConcurrencyConflictException>(() => EnterAsync(order, LabTestCatalog.Crp, 2, seen));
        await Assert.ThrowsAsync<InvalidStateTransitionException>(() => Laboratory.CancelOrderAsync(order, Ct));

        var wrong = await OrderAsync(visit, LabTestCatalog.Tsh);
        Assert.True((await Laboratory.ListForPatientOfAsync(visit, Ct))[0].CanCancel);
        await Laboratory.CancelOrderAsync(wrong, Ct);
        var line = (await Laboratory.ListForPatientOfAsync(visit, Ct)).Single(l => l.OrderId == wrong);
        Assert.Equal((LabOrderStatus.Cancelled, false), (line.OrderStatus, line.CanEnter));

        // The administrator sees that values were changed, but never the values.
        await SignInAsync(SeedCredentials.AdminUsername);
        var today = ClinicTime.Today(TimeProvider.System);
        var log = await _app.Get<IAuditService>().ListAsync(today.AddDays(-1), today.AddDays(1), Ct);
        var change = log.First(l => l.Subject == nameof(LabResult) && l.Action == AuditAction.Updated);
        Assert.Contains(nameof(LabResult.Value), change.Detail);
        Assert.DoesNotContain("12", change.Detail);
    }

    [Fact]
    public async Task Incomplete_forms_are_refused_before_the_database_is_asked()
    {
        await SignInAsync(SeedCredentials.InternalMedicineUsername);
        await Assert.ThrowsAsync<ValidationException>(() => OrderAsync(Guid.NewGuid()));
        await Assert.ThrowsAsync<ValidationException>(() => OrderAsync(Guid.NewGuid(), "YOK"));
        await Assert.ThrowsAsync<ValidationException>(() => Laboratory.EnterResultsAsync(
            new LabResultsModel { OrderId = Guid.NewGuid(), Values = new() { ["CRP"] = null } }, Ct));
        await Assert.ThrowsAsync<ValidationException>(() => Laboratory.EnterResultsAsync(
            new LabResultsModel { OrderId = Guid.NewGuid(), Values = new() { ["CRP"] = 100_000 } }, Ct));
    }
}
