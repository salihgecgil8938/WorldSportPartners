using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WorldSportPartners.Domain.Entities;

namespace WorldSportPartners.Infrastructure.Persistence.Configurations;

public class PartnerRequestConfiguration : IEntityTypeConfiguration<PartnerRequest>
{
    public void Configure(EntityTypeBuilder<PartnerRequest> builder)
    {
        builder.ToTable("partner_requests");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Message).HasMaxLength(1000);
        builder.Property(x => x.Intent).HasDefaultValue(Domain.Enums.PartnerRequestIntent.Partner);
        builder.HasIndex(x => new { x.FromUserProfileId, x.ToUserProfileId, x.SportId, x.Status });
        builder.HasOne(x => x.FromUserProfile).WithMany().HasForeignKey(x => x.FromUserProfileId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.ToUserProfile).WithMany().HasForeignKey(x => x.ToUserProfileId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Sport).WithMany().HasForeignKey(x => x.SportId).OnDelete(DeleteBehavior.Restrict);
    }
}
