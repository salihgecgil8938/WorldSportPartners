namespace WorldSportPartners.Domain.Entities;

public class SportProfile
{
    public Guid Id { get; set; }
    public Guid UserProfileId { get; set; }
    public UserProfile? UserProfile { get; set; }
    public Guid SportId { get; set; }
    public Sport? Sport { get; set; }

    /// <summary>beginner | intermediate | advanced</summary>
    public string? Level { get; set; }
    public string? Club { get; set; }
    public string? Availability { get; set; }
    public string? ExtraAttributesJson { get; set; }
}
