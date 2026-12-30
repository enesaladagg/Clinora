using System.Globalization;
using Clinora.DataAccess;
using Clinora.DataAccess.Context;
using Clinora.Entities.Clinical;
using Clinora.Entities.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Clinora.Tests.Persistence;

/// <summary>The seed depends on the run date, so it is verified on awkward days and hours.</summary>
public sealed class SeedCalendarTests
{
    [Theory]
    [InlineData("2026-12-31T07:00:00Z")] // Thursday, the day before a public holiday.
    [InlineData("2027-01-02T00:30:00Z")] // Saturday, just after the new year.
    [InlineData("2027-03-01T06:00:00Z")] // Monday, clinic opening.
    [InlineData("2027-06-13T22:30:00Z")] // Sunday UTC, already Monday in Istanbul.
    [InlineData("2027-07-30T11:10:00Z")] // Friday, in the middle of working hours.
    public async Task Seed_succeeds_and_stays_consistent_on_any_date(string instant)
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var now = DateTimeOffset.Parse(instant, CultureInfo.InvariantCulture);

        await using var database = new PostgresFixture { Clock = new FixedTimeProvider(now) };
        await database.InitializeAsync();
        await using var context = await database.CreateContextAsync(cancellationToken);

        var utc = now.UtcDateTime;
        Assert.True(await context.Appointments.CountAsync(a => a.StartAt > utc, cancellationToken) > 20);
        Assert.False(await context.Appointments.AnyAsync(
            a => a.StartAt > utc && a.Status == AppointmentStatus.Completed, cancellationToken));

        // Nobody works on New Year's Day.
        Assert.False(await context.Appointments.AnyAsync(
            a => a.StartAt >= new DateTime(2026, 12, 31, 21, 0, 0, DateTimeKind.Utc)
                && a.StartAt < new DateTime(2027, 1, 1, 21, 0, 0, DateTimeKind.Utc), cancellationToken));

        var statuses = await context.Treatments.OfType<MultiSessionTherapyPlan>()
            .Select(p => p.Status)
            .ToListAsync(cancellationToken);
        Assert.Equal(12, statuses.Count);
        Assert.Equal(5, statuses.Distinct().Count());

        // An open examination belongs to a patient who has arrived; a cancelled one has no prescription.
        var visits = await context.Treatments.OfType<OutpatientConsultation>()
            .Select(v => new { v.Status, Appointment = v.Appointment!.Status, Prescriptions = v.Prescriptions.Count })
            .ToListAsync(cancellationToken);
        Assert.Equal(3, visits.Count(v => v.Status == TreatmentStatus.InProgress));
        Assert.All(visits.Where(v => v.Status == TreatmentStatus.InProgress), v => Assert.Equal(AppointmentStatus.CheckedIn, v.Appointment));
        Assert.Contains(visits, v => v.Status == TreatmentStatus.Cancelled);
        Assert.All(visits.Where(v => v.Status == TreatmentStatus.Cancelled), v => Assert.Equal(0, v.Prescriptions));
        Assert.False(await context.Appointments.AnyAsync(
            a => a.EndAt <= utc && a.Status == AppointmentStatus.CheckedIn
                && !context.Treatments.Any(t => t.AppointmentId == a.Id), cancellationToken));
        Assert.True(await context.Prescriptions.AnyAsync(p => p.Items.Count > 1, cancellationToken));

        // Laboratory values never come from the future, and one patient has enough of them for a trend.
        Assert.False(await context.LabOrders.AnyAsync(o => o.OrderedAt > utc || o.ResultedAt > utc, cancellationToken));
        Assert.True(await context.Treatments.AnyAsync(
            t => t.Status == TreatmentStatus.InProgress && t.LabOrders.Count(o => o.Status == LabOrderStatus.Completed) == 3,
            cancellationToken));

        // Reports never come from the future either, and at least one has a picture.
        Assert.False(await context.ImagingOrders.AnyAsync(o => o.OrderedAt > utc || o.ReportedAt > utc, cancellationToken));
        Assert.True(await context.ImagingOrders.AnyAsync(
            o => o.Status == ImagingStatus.Reported && o.ImageCount == 1 && o.Images.Count == 1, cancellationToken));

        // Running the start-up again changes nothing.
        var before = await context.Appointments.CountAsync(cancellationToken) + await context.Patients.CountAsync(cancellationToken);
        await database.Services.GetRequiredService<IDatabaseInitializer>().InitializeAsync(cancellationToken: cancellationToken);
        Assert.Equal(before, await context.Appointments.CountAsync(cancellationToken) + await context.Patients.CountAsync(cancellationToken));
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
