using System.Globalization;
using Clinora.Entities.Clinical;
using Clinora.Entities.Enums;
using Microsoft.EntityFrameworkCore;

namespace Clinora.Tests.Persistence;

/// <summary>The seed depends on the run date, so it is verified on awkward days and hours.</summary>
public sealed class SeedCalendarTests
{
    [Theory]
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

        var statuses = await context.Treatments.OfType<MultiSessionTherapyPlan>()
            .Select(p => p.Status)
            .ToListAsync(cancellationToken);
        Assert.Equal(12, statuses.Count);
        Assert.Equal(5, statuses.Distinct().Count());
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
