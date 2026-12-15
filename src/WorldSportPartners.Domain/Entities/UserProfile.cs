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
    /// <summary>When the user accepted personal-data / privacy terms (registration).</summary>
    public DateTimeOffset? PrivacyConsentAt { get; set; }
    /// <summary>When the user accepted in-app messaging rules (registration).</summary>
    public DateTimeOffset? MessagingRulesConsentAt { get; set; }
    /// <summary>When the user re-confirmed privacy + messaging rules on the Messages page.</summary>
    public DateTimeOffset? MessagingPageConsentAt { get; set; }
    /// <summary>Version string of the consent copy the user accepted (e.g. 2026-12-02).</summary>
    public string? ConsentVersion { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public bool IsActive { get; set; } = true;
    /// <summary>Soft-delete timestamp. When set, user is hidden from default admin lists and treated as inactive.</summary>
    public DateTimeOffset? DeletedAt { get; set; }
    /// <summary>Staff/admin account — excluded from partner search &amp; feed; admin panel only.</summary>
    public bool IsAdmin { get; set; }

    /// <summary>Seed/demo bot account. Visible in search like a real user, flagged only for admins / cleanup.</summary>
    public bool IsBot { get; set; }

    /// <summary>Offers coaching / lessons. At least one of IsCoach / IsAthlete must be true.</summary>
    public bool IsCoach { get; set; }
    /// <summary>Looks for practice partners. Existing users default to athlete.</summary>
    public bool IsAthlete { get; set; } = true;
    /// <summary>Calendar year coaching started (required when IsCoach).</summary>
    public int? CoachStartYear { get; set; }
    /// <summary>Calendar year playing as athlete started (required when IsAthlete).</summary>
    public int? AthleteStartYear { get; set; }
    /// <summary>Optional coach hourly rate.</summary>
    public decimal? CoachHourlyRate { get; set; }
    /// <summary>ISO 4217 currency for CoachHourlyRate (user override allowed).</summary>
    public string? CoachHourlyCurrency { get; set; }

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
