using WorldSportPartners.Domain.Entities;
using WorldSportPartners.Domain.Enums;
using WorldSportPartners.Infrastructure.Persistence;

namespace WorldSportPartners.Infrastructure.Services;

public static class NotificationWriter
{
    public static Notification Create(
        Guid userProfileId,
        NotificationKind kind,
        string title,
        string body,
        string? href = null,
        Guid? relatedEntityId = null)
    {
        return new Notification
        {
            Id = Guid.NewGuid(),
            UserProfileId = userProfileId,
            Kind = kind,
            Title = title.Trim(),
            Body = body.Trim(),
            Href = string.IsNullOrWhiteSpace(href) ? null : href.Trim(),
            RelatedEntityId = relatedEntityId,
            IsRead = false,
            CreatedAt = DateTimeOffset.UtcNow
        };
    }

    public static async Task AddAsync(
        AppDbContext db,
        Guid userProfileId,
        NotificationKind kind,
        string title,
        string body,
        string? href = null,
        Guid? relatedEntityId = null,
        CancellationToken ct = default)
    {
        db.Notifications.Add(Create(userProfileId, kind, title, body, href, relatedEntityId));
        await db.SaveChangesAsync(ct);
    }
}
