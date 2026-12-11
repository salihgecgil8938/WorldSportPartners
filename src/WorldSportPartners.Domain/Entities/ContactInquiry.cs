using WorldSportPartners.Domain.Enums;

namespace WorldSportPartners.Domain.Entities;

/// <summary>
/// Public contact / advertising / request form submissions visible to admins.
/// </summary>
public class ContactInquiry
{
    public Guid Id { get; set; }
    public ContactInquiryKind Kind { get; set; } = ContactInquiryKind.Request;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string Subject { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public Guid? UserProfileId { get; set; }
    public UserProfile? UserProfile { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? ReadAt { get; set; }
}
