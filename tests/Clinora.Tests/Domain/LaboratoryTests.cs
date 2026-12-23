using Clinora.Entities.Clinical;
using Clinora.Entities.Enums;
using Clinora.Entities.Exceptions;

namespace Clinora.Tests.Domain;

public sealed class LaboratoryTests
{
    private static readonly DateTime Now = new(2026, 12, 23, 9, 0, 0, DateTimeKind.Utc);

    private static OutpatientConsultation OpenVisit()
    {
        var visit = new OutpatientConsultation();
        visit.Start(Now);
        return visit;
    }

    private static LabOrder Order(params string[] codes)
        => OpenVisit().OrderLabTests(codes.Select(LabTestCatalog.Find), Gender.Female, Now);

    [Fact]
    public void The_catalogue_has_unique_codes_and_usable_limits()
    {
        Assert.Equal(LabTestCatalog.All.Count, LabTestCatalog.All.Select(t => t.Code).Distinct().Count());
        Assert.All(LabTestCatalog.All.SelectMany(t => new[] { t.Female, t.Male }), range =>
        {
            Assert.True(range.Low is not null || range.High is not null);
            Assert.False(range.Low >= range.High);
        });
        Assert.Throws<DomainException>(() => LabTestCatalog.Find("YOK"));
    }

    [Theory]
    [InlineData(11.9, LabFlag.Low)]
    [InlineData(12, LabFlag.Normal)]
    [InlineData(16, LabFlag.Normal)]
    [InlineData(16.1, LabFlag.High)]
    public void A_value_is_judged_against_its_limits(double value, LabFlag expected)
    {
        var order = Order(LabTestCatalog.Hemoglobin);
        Assert.Null(Assert.Single(order.Results).Flag);

        order.EnterResults(new Dictionary<string, decimal?> { [LabTestCatalog.Hemoglobin] = (decimal)value }, Now);

        Assert.Equal(expected, order.Results.First().Flag);
    }

    [Fact]
    public void Limits_follow_the_gender_and_may_be_open_on_one_side()
    {
        var woman = Assert.Single(Order(LabTestCatalog.Hemoglobin).Results);
        var man = Assert.Single(OpenVisit()
            .OrderLabTests([LabTestCatalog.Find(LabTestCatalog.Hemoglobin)], Gender.Male, Now).Results);
        Assert.Equal((12m, 16m), (woman.ReferenceLow!.Value, woman.ReferenceHigh!.Value));
        Assert.Equal((13.5m, 17.5m), (man.ReferenceLow!.Value, man.ReferenceHigh!.Value));

        Assert.Equal(LabFlag.Normal, LabResult.FlagOf(0, null, 5));
        Assert.Equal(LabFlag.High, LabResult.FlagOf(5.1m, null, 5));
        Assert.Equal(LabFlag.Low, LabResult.FlagOf(39, 40, null));
    }

    [Fact]
    public void Tests_are_ordered_only_during_the_visit_and_once_each()
    {
        var planned = new OutpatientConsultation();
        var crp = LabTestCatalog.Find(LabTestCatalog.Crp);
        Assert.Throws<InvalidStateTransitionException>(() => planned.OrderLabTests([crp], Gender.Male, Now));

        var visit = OpenVisit();
        Assert.Throws<DomainException>(() => visit.OrderLabTests([], Gender.Male, Now));
        Assert.Throws<DomainException>(() => visit.OrderLabTests([crp, crp], Gender.Male, Now));
        Assert.Empty(visit.LabOrders);

        visit.OrderLabTests([crp], Gender.Male, Now);
        Assert.Single(visit.LabOrders);
    }

    [Fact]
    public void A_report_may_come_in_parts()
    {
        var order = Order(LabTestCatalog.Crp, LabTestCatalog.Tsh);

        order.EnterResults(new Dictionary<string, decimal?> { [LabTestCatalog.Crp] = 3.456m }, Now);
        Assert.Equal(LabOrderStatus.Requested, order.Status);
        Assert.Equal(3.46m, order.Results.First().Value);

        order.EnterResults(new Dictionary<string, decimal?> { [LabTestCatalog.Tsh] = 2 }, Now.AddDays(1));
        Assert.Equal(LabOrderStatus.Completed, order.Status);
        Assert.Equal(Now.AddDays(1), order.ResultedAt);
    }

    [Fact]
    public void Impossible_or_foreign_values_are_refused()
    {
        var order = Order(LabTestCatalog.Crp);

        Assert.Throws<DomainException>(() => order.EnterResults(new Dictionary<string, decimal?>(), Now));
        Assert.Throws<DomainException>(
            () => order.EnterResults(new Dictionary<string, decimal?> { [LabTestCatalog.Crp] = -1 }, Now));
        Assert.Throws<DomainException>(
            () => order.EnterResults(new Dictionary<string, decimal?> { [LabTestCatalog.Tsh] = 1 }, Now));
        Assert.Null(order.ResultedAt);
    }

    [Fact]
    public void Only_an_order_without_values_can_be_cancelled()
    {
        var order = Order(LabTestCatalog.Crp);
        order.Cancel();
        Assert.Equal(LabOrderStatus.Cancelled, order.Status);
        Assert.Throws<InvalidStateTransitionException>(order.Cancel);
        Assert.Throws<InvalidStateTransitionException>(
            () => order.EnterResults(new Dictionary<string, decimal?> { [LabTestCatalog.Crp] = 1 }, Now));

        var reported = Order(LabTestCatalog.Crp);
        reported.EnterResults(new Dictionary<string, decimal?> { [LabTestCatalog.Crp] = 1 }, Now);
        Assert.Throws<InvalidStateTransitionException>(reported.Cancel);
    }
}
