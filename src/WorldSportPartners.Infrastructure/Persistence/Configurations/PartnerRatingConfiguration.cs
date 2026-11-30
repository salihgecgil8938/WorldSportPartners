using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WorldSportPartners.Domain.Entities;

namespace WorldSportPartners.Infrastructure.Persistence.Configurations;

public class PartnerRatingConfiguration : IEntityTypeConfiguration<PartnerRating>
{
    public void Configure(EntityTypeBuilder<PartnerRating> builder)
    {
        builder.ToTable("partner_ratings");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Comment).HasMaxLength(1000);
        builder.HasIndex(x => new { x.TrainingSessionId, x.FromUserProfileId }).IsUnique();
        builder.HasIndex(x => x.ToUserProfileId);
        builder.HasOne(x => x.TrainingSession).WithMany(x => x.Ratings).HasForeignKey(x => x.TrainingSessionId);
        builder.HasOne(x => x.FromUserProfile).WithMany().HasForeignKey(x => x.FromUserProfileId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.ToUserProfile).WithMany().HasForeignKey(x => x.ToUserProfileId).OnDelete(DeleteBehavior.Restrict);
    }
}
