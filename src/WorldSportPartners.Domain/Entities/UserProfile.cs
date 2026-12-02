namespace WorldSportPartners.Domain.Entities;

public class UserProfile
{
    public Guid Id { get; set; }
    public string IdentityUserId { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    /// <summary>Primary / home location (optional). Multi-place presence uses Availabilities.</summary>
    public Guid? LocationId { get; set; }
    public Location? Location { get; set; }
    /// <summary>Default gym / club / venue name.</summary>
    public string? PreferredVenue { get; set; }
    /// <summary>Required bio: sports history / about the athlete.</summary>
    public string AboutText { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public bool IsActive { get; set; } = true;

    // Denormalized rating aggregates (recomputed when a rating is received).
    public double AvgReliability { get; set; }
    public double AvgSkillMatch { get; set; }
    public double AvgSportsmanship { get; set; }
    public double AvgCommunication { get; set; }
    public double OverallRating { get; set; }
    public int RatingCount { get; set; }

    public ICollection<SportProfile> SportProfiles { get; set; } = new List<SportProfile>();
    public ICollection<UserLocationAvailability> Availabilities { get; set; } = new List<UserLocationAvailability>();
}
