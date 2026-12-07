using Clinora.Entities.Common;

namespace Clinora.DataAccess.Seed;

/// <summary>Keeps seeded appointments free of doctor and patient overlaps.</summary>
internal sealed class SeedSlotBook
{
    public static readonly (TimeOnly Start, TimeOnly End)[] WorkingBlocks =
    [
        (new TimeOnly(9, 0), new TimeOnly(12, 0)),
        (new TimeOnly(13, 0), new TimeOnly(17, 0)),
    ];

    private readonly Dictionary<Guid, List<(DateTime Start, DateTime End)>> _busy = [];
    private readonly Random _random;

    public SeedSlotBook(Random random) => _random = random;

    /// <summary>Reserves a random free slot on the date, or returns null when the day is full.</summary>
    public (DateTime Start, DateTime End)? TryBook(Guid doctorId, Guid patientId, DateOnly date, int minutes)
    {
        var candidates = new List<TimeOnly>();
        foreach (var block in WorkingBlocks)
        {
            for (var start = block.Start; start.AddMinutes(minutes) <= block.End; start = start.AddMinutes(minutes))
            {
                candidates.Add(start);
            }
        }

        var offset = _random.Next(candidates.Count);
        for (var i = 0; i < candidates.Count; i++)
        {
            var start = ClinicTime.ToUtc(date, candidates[(offset + i) % candidates.Count]);
            var end = start.AddMinutes(minutes);
            if (IsFree(doctorId, start, end) && IsFree(patientId, start, end))
            {
                Reserve(doctorId, start, end);
                Reserve(patientId, start, end);
                return (start, end);
            }
        }

        return null;
    }

    private bool IsFree(Guid ownerId, DateTime start, DateTime end)
        => !_busy.TryGetValue(ownerId, out var slots) || slots.TrueForAll(s => end <= s.Start || start >= s.End);

    private void Reserve(Guid ownerId, DateTime start, DateTime end)
    {
        if (!_busy.TryGetValue(ownerId, out var slots))
        {
            slots = [];
            _busy.Add(ownerId, slots);
        }

        slots.Add((start, end));
    }
}
