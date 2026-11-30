using System.Text.Json;

namespace WorldSportPartners.Infrastructure.Persistence;

public static class LocationSeed
{
    public const string Region = "europe";
    public const int SeedVersion = 1;

    public static EuropeLocationSeedData LoadEurope()
    {
        var assembly = typeof(LocationSeed).Assembly;
        const string resourceName = "WorldSportPartners.Infrastructure.Persistence.Data.europe-locations.json";

        using var stream = assembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException($"Missing embedded resource: {resourceName}");

        var data = JsonSerializer.Deserialize<EuropeLocationSeedData>(stream, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        }) ?? throw new InvalidOperationException("Failed to parse europe-locations.json");

        return data;
    }
}

public sealed class EuropeLocationSeedData
{
    public int Version { get; set; }
    public string Region { get; set; } = "";
    public EuropeSeedStats Stats { get; set; } = new();
    public List<EuropeLocationRow> Locations { get; set; } = new();
}

public sealed class EuropeSeedStats
{
    public int Countries { get; set; }
    public int Cities { get; set; }
    public int Districts { get; set; }
}

public sealed class EuropeLocationRow
{
    public Guid Id { get; set; }
    public Guid? ParentId { get; set; }
    public string Code { get; set; } = "";
    public string NameEn { get; set; } = "";
    public string NameTr { get; set; } = "";
    public int Level { get; set; }
    public bool IsActive { get; set; } = true;
}
