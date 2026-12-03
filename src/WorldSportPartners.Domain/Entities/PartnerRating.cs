namespace WorldSportPartners.Domain.Entities;

/// <summary>
/// One mutual training → one rating per direction. Dimensions: reliability, skill match, sportsmanship, communication.
/// </summary>
public class PartnerRating
{
    public Guid Id { get; set; }
    public Guid TrainingSessionId { get; set; }
    public TrainingSession? TrainingSession { get; set; }
    public Guid FromUserProfileId { get; set; }
    public UserProfile? FromUserProfile { get; set; }
    public Guid ToUserProfileId { get; set; }
    public UserProfile? ToUserProfile { get; set; }

    /// <summary>Showed up / kept commitments (1–5).</summary>
    public int Reliability { get; set; }
    /// <summary>Level matched the profile / good playing match (1–5).</summary>
    public int SkillMatch { get; set; }
    /// <summary>Fair play and respect (1–5).</summary>
    public int Sportsmanship { get; set; }
    /// <summary>Clear and responsive communication (1–5).</summary>
    public int Communication { get; set; }

    public string? Comment { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public double SessionAverage =>
        (Reliability + SkillMatch + Sportsmanship + Communication) / 4.0;
}
