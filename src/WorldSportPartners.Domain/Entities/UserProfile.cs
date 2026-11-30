namespace WorldSportPartners.Domain.Entities;

public class UserProfile
{
    public Guid Id { get; set; }
    public string IdentityUserId { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public Guid? LocationId { get; set; }
    public Location? Location { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public bool IsActive { get; set; } = true;

    public ICollection<SportProfile> SportProfiles { get; set; } = new List<SportProfile>();
}
