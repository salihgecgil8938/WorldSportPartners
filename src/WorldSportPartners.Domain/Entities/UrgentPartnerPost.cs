namespace WorldSportPartners.Domain.Entities;

/// <summary>
/// Short-lived “need a partner now” board post. Structured fields only (no free text).
/// </summary>
public class UrgentPartnerPost
{
    public Guid Id { get; set; }
    public Guid UserProfileId { get; set; }
    public UserProfile? UserProfile { get; set; }
    public Guid SportId { get; set; }
    public Sport? Sport { get; set; }
    public Guid CityLocationId { get; set; }
    public Location? CityLocation { get; set; }
    public DateTimeOffset PlayAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset? CancelledAt { get; set; }
    public DateTimeOffset? HiddenAt { get; set; }
}
