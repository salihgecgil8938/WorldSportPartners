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
    public DbSet<PartnerRequest> PartnerRequests => Set<PartnerRequest>();
    public DbSet<ChatMessage> ChatMessages => Set<ChatMessage>();
    public DbSet<UserLocationAvailability> UserLocationAvailabilities => Set<UserLocationAvailability>();
    public DbSet<TrainingSession> TrainingSessions => Set<TrainingSession>();
    public DbSet<PartnerRating> PartnerRatings => Set<PartnerRating>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<ContactInquiry> ContactInquiries => Set<ContactInquiry>();
    public DbSet<UrgentPartnerPost> UrgentPartnerPosts => Set<UrgentPartnerPost>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}
