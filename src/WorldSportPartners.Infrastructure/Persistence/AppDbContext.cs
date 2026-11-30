using Microsoft.EntityFrameworkCore;
using WorldSportPartners.Domain.Entities;

namespace WorldSportPartners.Infrastructure.Persistence;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<Sport> Sports => Set<Sport>();
    public DbSet<Location> Locations => Set<Location>();
    public DbSet<UserProfile> UserProfiles => Set<UserProfile>();
    public DbSet<SportProfile> SportProfiles => Set<SportProfile>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}
