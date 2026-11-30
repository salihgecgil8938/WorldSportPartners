namespace WorldSportPartners.Domain.Entities;

/// <summary>
/// User profile placeholder. Table tennis critical fields: level, club, availability.
/// </summary>
public class UserProfile
{
    public Guid Id { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public Guid? LocationId { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
