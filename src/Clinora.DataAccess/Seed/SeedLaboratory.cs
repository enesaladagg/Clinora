using Clinora.Entities.Clinical;
using Clinora.Entities.Enums;
using Clinora.Entities.Scheduling;

namespace Clinora.DataAccess.Seed;

/// <summary>
/// Laboratory values that fit the diagnosis of a seeded record. It has a random source of its own, so
/// the rest of the demo data stays what it was before laboratory results existed.
/// </summary>
internal sealed class SeedLaboratory(DateTime now)
{
    private const int RandomSeed = 20261223;
    private const int FollowUpDays = 4;

    private readonly Random _random = new(RandomSeed);

    /// <summary>Two inflammation markers repeated during a therapy plan; they fall as the patient recovers.</summary>
    public void FollowInflammation(ClinicalRecord record, Gender gender, DateTime startedAt)
    {
        var crp = Between(14, 24);
        var sedimentation = Between(32, 46);
        for (var visit = 0; visit < 3; visit++)
        {
            var orderedAt = startedAt.AddDays(visit * FollowUpDays);
            if (orderedAt > now)
            {
                return;
            }

            Add(record, gender, orderedAt, isOpen: false,
                (LabTestCatalog.Crp, crp), (LabTestCatalog.Sedimentation, decimal.Round(sedimentation)));
            crp = decimal.Round(crp * 0.45m, 1);
            sedimentation *= 0.6m;
        }
    }

    public void OrderFor(ClinicalRecord record, Gender gender, Appointment appointment, bool isOpen)
    {
        (string, decimal)[] values = record.DiagnosisCode switch
        {
            // Iron deficiency: little haemoglobin, small cells, empty stores.
            "D50.9" =>
            [
                (LabTestCatalog.Hemoglobin, Between(9, 11)), (LabTestCatalog.MeanCellVolume, Between(68, 77)),
                (LabTestCatalog.Ferritin, Between(4, 11)),
            ],
            "I10" =>
            [
                (LabTestCatalog.Glucose, decimal.Round(Between(82, 122))), (LabTestCatalog.Creatinine, Between(0.7, 0.9, 2)),
                (LabTestCatalog.Potassium, Between(3.7, 4.9)), (LabTestCatalog.Ldl, decimal.Round(Between(104, 172))),
            ],
            "R00.2" =>
            [
                (LabTestCatalog.Hemoglobin, Between(13.6, 15.6)), (LabTestCatalog.Potassium, Between(3.7, 4.9)),
                (LabTestCatalog.Tsh, Between(0.9, 3.6, 2)),
            ],
            _ => [],
        };
        if (values.Length > 0)
        {
            Add(record, gender, appointment.StartAt, isOpen, values);
        }
    }

    /// <summary>The values of an open visit are still on their way.</summary>
    private void Add(
        ClinicalRecord record, Gender gender, DateTime orderedAt, bool isOpen, params (string Code, decimal Value)[] values)
    {
        var order = record.OrderLabTests(values.Select(v => LabTestCatalog.Find(v.Code)), gender, orderedAt);
        order.CreatedAt = orderedAt;
        foreach (var result in order.Results)
        {
            result.CreatedAt = orderedAt;
        }

        var reportedAt = orderedAt.AddHours(2);
        if (!isOpen && reportedAt <= now)
        {
            order.EnterResults(values.ToDictionary(v => v.Code, v => (decimal?)v.Value), reportedAt);
        }
    }

    private decimal Between(double low, double high, int decimals = 1)
        => decimal.Round((decimal)(low + (_random.NextDouble() * (high - low))), decimals);
}
