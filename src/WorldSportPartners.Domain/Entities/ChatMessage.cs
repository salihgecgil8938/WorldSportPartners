namespace WorldSportPartners.Domain.Entities;

/// <summary>
/// Message between accepted partners only. PartnerRequestId must be Accepted.
/// </summary>
public class ChatMessage
{
    public Guid Id { get; set; }
    public Guid PartnerRequestId { get; set; }
    public PartnerRequest? PartnerRequest { get; set; }
    public Guid SenderProfileId { get; set; }
    public UserProfile? SenderProfile { get; set; }
    public string Body { get; set; } = string.Empty;
    public DateTimeOffset SentAt { get; set; } = DateTimeOffset.UtcNow;
    public bool IsRead { get; set; }
}
