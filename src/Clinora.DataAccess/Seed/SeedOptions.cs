namespace Clinora.DataAccess.Seed;

/// <summary>Settings of the demo data; the password is only needed while the database is still empty.</summary>
internal sealed record SeedOptions(string? DemoPassword);
