namespace WorldSportPartners.Domain.Entities;

/// <summary>
/// Hierarchical location (country → sub-levels). Managed by admin; seeded for global coverage.
/// </summary>
public class Location
{
    public Guid Id { get; set; }
    public Guid? ParentId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int Level { get; set; }
    public bool IsActive { get; set; } = true;
}
