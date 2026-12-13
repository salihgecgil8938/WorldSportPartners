using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WorldSportPartners.Domain.Entities;

namespace WorldSportPartners.Infrastructure.Persistence.Configurations;

public class UrgentPartnerPostConfiguration : IEntityTypeConfiguration<UrgentPartnerPost>
{
    public void Configure(EntityTypeBuilder<UrgentPartnerPost> builder)
    {
        builder.ToTable("urgent_partner_posts");
        builder.HasKey(x => x.Id);
        builder.HasIndex(x => x.ExpiresAt);
        builder.HasIndex(x => new { x.UserProfileId, x.CreatedAt });
        builder.HasOne(x => x.UserProfile)
            .WithMany()
            .HasForeignKey(x => x.UserProfileId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Sport)
            .WithMany()
            .HasForeignKey(x => x.SportId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.CityLocation)
            .WithMany()
            .HasForeignKey(x => x.CityLocationId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
