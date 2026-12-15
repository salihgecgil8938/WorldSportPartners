using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WorldSportPartners.Domain.Entities;

namespace WorldSportPartners.Infrastructure.Persistence.Configurations;

public class UserProfileConfiguration : IEntityTypeConfiguration<UserProfile>
{
    public void Configure(EntityTypeBuilder<UserProfile> builder)
    {
        builder.ToTable("user_profiles");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.IdentityUserId).HasMaxLength(64).IsRequired();
        builder.Property(x => x.DisplayName).HasMaxLength(128).IsRequired();
        builder.Property(x => x.Email).HasMaxLength(256).IsRequired();
        builder.HasIndex(x => x.IdentityUserId).IsUnique();
        // Case-sensitive column; register/bootstrap normalize emails to lower-invariant before save.
        builder.HasIndex(x => x.Email).IsUnique();
        builder.Property(x => x.PreferredVenue).HasMaxLength(200);
        builder.Property(x => x.AboutText).HasMaxLength(2000).IsRequired();
        builder.Property(x => x.IsCoach).HasDefaultValue(false);
        builder.Property(x => x.IsAthlete).HasDefaultValue(true);
        builder.Property(x => x.CoachHourlyRate).HasPrecision(10, 2);
        builder.Property(x => x.CoachHourlyCurrency).HasMaxLength(3);
        builder.Property(x => x.IsBot).HasDefaultValue(false);
        builder.HasIndex(x => x.IsBot);
        builder.HasIndex(x => x.IsCoach);
        builder.HasIndex(x => x.DeletedAt);
        builder.HasOne(x => x.Location).WithMany().HasForeignKey(x => x.LocationId).OnDelete(DeleteBehavior.SetNull);
    }
}
