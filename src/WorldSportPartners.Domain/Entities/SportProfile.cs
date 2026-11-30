namespace WorldSportPartners.Domain.Entities;

/// <summary>
/// Per-sport profile attributes. For table tennis: level, club, availability (+ hand, etc. later).
/// Attribute values stored as JSON until schema stabilizes per sport.
/// </summary>
public class SportProfile
{
    public Guid Id { get; set; }
    public Guid UserProfileId { get; set; }
    public Guid SportId { get; set; }

    /// <summary>e.g. beginner / intermediate / advanced — domain values TBD.</summary>
    public string? Level { get; set; }

    public string? Club { get; set; }

    /// <summary>Free-form or structured availability text for v1 skeleton.</summary>
    public string? Availability { get; set; }

    /// <summary>Extensible attributes (handedness, preferred grip, etc.).</summary>
    public string? ExtraAttributesJson { get; set; }
}
