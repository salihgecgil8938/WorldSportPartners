namespace WorldSportPartners.Domain.Entities;

/// <summary>
/// Hierarchical location. Level 0 = country (ISO 3166-1), then region/city via admin.
/// </summary>
public class Location
{
    public Guid Id { get; set; }
    public Guid? ParentId { get; set; }
    public Location? Parent { get; set; }
    public string Code { get; set; } = string.Empty;
    public string NameEn { get; set; } = string.Empty;
    public string NameTr { get; set; } = string.Empty;
    public int Level { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<Location> Children { get; set; } = new List<Location>();
}
