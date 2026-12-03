using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WorldSportPartners.Domain.Entities;

namespace WorldSportPartners.Infrastructure.Persistence.Configurations;

public class UserLocationAvailabilityConfiguration : IEntityTypeConfiguration<UserLocationAvailability>
{
    public void Configure(EntityTypeBuilder<UserLocationAvailability> builder)
    {
        builder.ToTable("user_location_availabilities");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.VenueName).HasMaxLength(200);
        builder.Property(x => x.Note).HasMaxLength(500);
        builder.HasIndex(x => new { x.UserProfileId, x.FromDate, x.ToDate });
        builder.HasIndex(x => new { x.LocationId, x.FromDate, x.ToDate });
        builder.HasOne(x => x.UserProfile).WithMany(x => x.Availabilities).HasForeignKey(x => x.UserProfileId);
        builder.HasOne(x => x.Location).WithMany().HasForeignKey(x => x.LocationId).OnDelete(DeleteBehavior.Restrict);
    }
}
