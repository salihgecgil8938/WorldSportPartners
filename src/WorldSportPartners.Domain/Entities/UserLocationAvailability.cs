namespace WorldSportPartners.Domain.Entities;

/// <summary>
/// A user can be present in multiple places over date ranges and search for partners there.
/// </summary>
public class UserLocationAvailability
{
    public Guid Id { get; set; }
    public Guid UserProfileId { get; set; }
    public UserProfile? UserProfile { get; set; }
    public Guid LocationId { get; set; }
    public Location? Location { get; set; }
    /// <summary>Gym / club / court name for this presence window.</summary>
    public string? VenueName { get; set; }
    public DateOnly FromDate { get; set; }
    public DateOnly ToDate { get; set; }
    public string? Note { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
