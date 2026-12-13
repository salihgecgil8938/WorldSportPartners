using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WorldSportPartners.Domain.Entities;

namespace WorldSportPartners.Infrastructure.Persistence.Configurations;

public class SportProfileConfiguration : IEntityTypeConfiguration<SportProfile>
{
    public void Configure(EntityTypeBuilder<SportProfile> builder)
    {
        builder.ToTable("sport_profiles");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Level).HasMaxLength(32);
        builder.Property(x => x.Club).HasMaxLength(128);
        builder.Property(x => x.Availability).HasMaxLength(512);
        builder.HasIndex(x => new { x.UserProfileId, x.SportId }).IsUnique();
        builder.HasOne(x => x.UserProfile).WithMany(x => x.SportProfiles).HasForeignKey(x => x.UserProfileId);
        builder.HasOne(x => x.Sport).WithMany().HasForeignKey(x => x.SportId).OnDelete(DeleteBehavior.Restrict);
    }
}
