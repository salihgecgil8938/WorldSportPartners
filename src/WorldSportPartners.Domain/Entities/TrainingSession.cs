namespace WorldSportPartners.Domain.Entities;

/// <summary>
/// Confirmed joint training after an accepted partnership. Both sides must confirm before ratings unlock.
/// </summary>
public class TrainingSession
{
    public Guid Id { get; set; }
    public Guid PartnerRequestId { get; set; }
    public PartnerRequest? PartnerRequest { get; set; }
    public Guid CreatedByProfileId { get; set; }
    public UserProfile? CreatedByProfile { get; set; }
    public DateOnly SessionDate { get; set; }
    public Guid? LocationId { get; set; }
    public Location? Location { get; set; }
    public string? VenueName { get; set; }
    public bool FromConfirmed { get; set; }
    public bool ToConfirmed { get; set; }
    public DateTimeOffset? FromConfirmedAt { get; set; }
    public DateTimeOffset? ToConfirmedAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public bool IsFullyConfirmed => FromConfirmed && ToConfirmed;

    public ICollection<PartnerRating> Ratings { get; set; } = new List<PartnerRating>();
}
