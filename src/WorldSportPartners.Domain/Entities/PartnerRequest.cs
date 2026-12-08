using WorldSportPartners.Domain.Enums;

namespace WorldSportPartners.Domain.Entities;

public class PartnerRequest
{
    public Guid Id { get; set; }
    public Guid FromUserProfileId { get; set; }
    public UserProfile? FromUserProfile { get; set; }
    public Guid ToUserProfileId { get; set; }
    public UserProfile? ToUserProfile { get; set; }
    public Guid SportId { get; set; }
    public Sport? Sport { get; set; }
    public PartnerRequestStatus Status { get; set; } = PartnerRequestStatus.Pending;
    /// <summary>Partner match, lesson ask, or contact — soft label only.</summary>
    public PartnerRequestIntent Intent { get; set; } = PartnerRequestIntent.Partner;
    public string? Message { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? RespondedAt { get; set; }
}
