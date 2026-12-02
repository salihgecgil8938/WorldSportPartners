using System.Text.Json;

namespace WorldSportPartners.Infrastructure.Persistence;

public static class LocationSeed
{
    public const string Region = "world";
    public const int SeedVersion = 2;

    public static WorldLocationSeedData LoadWorld()
    {
        var assembly = typeof(LocationSeed).Assembly;
        const string resourceName = "WorldSportPartners.Infrastructure.Persistence.Data.world-locations.json";

        using var stream = assembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException($"Missing embedded resource: {resourceName}");

        var data = JsonSerializer.Deserialize<WorldLocationSeedData>(stream, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        }) ?? throw new InvalidOperationException("Failed to parse world-locations.json");

        return data;
    }

    /// <summary>Deterministic Turkey country id from world seed (ISO TR).</summary>
    public static Guid TurkeyCountryId { get; } = Guid.Parse("e3351804-5a3e-58ba-b09a-54ee463495df");
}

public sealed class WorldLocationSeedData
{
    public int Version { get; set; }
    public string Region { get; set; } = "";
    public WorldSeedStats Stats { get; set; } = new();
    public List<WorldLocationRow> Locations { get; set; } = new();
}

public sealed class WorldSeedStats
{
    public int Countries { get; set; }
    public int Cities { get; set; }
    public int Districts { get; set; }
}

public sealed class WorldLocationRow
{
    public Guid Id { get; set; }
    public Guid? ParentId { get; set; }
    public string Code { get; set; } = "";
    public string NameEn { get; set; } = "";
    public string NameTr { get; set; } = "";
    public int Level { get; set; }
    public bool IsActive { get; set; } = true;
}
