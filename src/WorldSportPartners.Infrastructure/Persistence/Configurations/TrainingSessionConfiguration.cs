using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WorldSportPartners.Domain.Entities;

namespace WorldSportPartners.Infrastructure.Persistence.Configurations;

public class TrainingSessionConfiguration : IEntityTypeConfiguration<TrainingSession>
{
    public void Configure(EntityTypeBuilder<TrainingSession> builder)
    {
        builder.ToTable("training_sessions");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.VenueName).HasMaxLength(200);
        builder.HasIndex(x => x.PartnerRequestId);
        builder.HasOne(x => x.PartnerRequest).WithMany().HasForeignKey(x => x.PartnerRequestId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.CreatedByProfile).WithMany().HasForeignKey(x => x.CreatedByProfileId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Location).WithMany().HasForeignKey(x => x.LocationId).OnDelete(DeleteBehavior.SetNull);
    }
}
