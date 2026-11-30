using WorldSportPartners.Domain.Entities;

namespace WorldSportPartners.Infrastructure.Persistence;

/// <summary>
/// Placeholder seed data. First sport: Table Tennis (masa tenisi).
/// Call from migration / startup once DB is wired.
/// </summary>
public static class SportSeed
{
    public static readonly Guid TableTennisId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    public static IEnumerable<Sport> GetSports()
    {
        yield return new Sport
        {
            Id = TableTennisId,
            Code = "table-tennis",
            Name = "Table Tennis",
            IsActive = true,
            CreatedAt = DateTimeOffset.UtcNow
        };
        // Additional sports will be added via admin CRUD.
    }
}
