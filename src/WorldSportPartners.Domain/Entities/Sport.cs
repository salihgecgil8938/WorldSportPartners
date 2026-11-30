namespace WorldSportPartners.Domain.Entities;

/// <summary>
/// Sport type managed via admin. First seeded sport: Table Tennis (masa tenisi).
/// </summary>
public class Sport
{
    public Guid Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
