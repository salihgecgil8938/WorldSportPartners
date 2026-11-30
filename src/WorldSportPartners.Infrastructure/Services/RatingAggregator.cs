using Microsoft.EntityFrameworkCore;
using WorldSportPartners.Infrastructure.Persistence;

namespace WorldSportPartners.Infrastructure.Services;

public static class RatingAggregator
{
    public static async Task RefreshProfileAsync(AppDbContext db, Guid profileId, CancellationToken ct)
    {
        var rows = await db.PartnerRatings.AsNoTracking()
            .Where(r => r.ToUserProfileId == profileId)
            .Select(r => new { r.Reliability, r.SkillMatch, r.Sportsmanship, r.Communication })
            .ToListAsync(ct);

        var profile = await db.UserProfiles.FirstOrDefaultAsync(p => p.Id == profileId, ct);
        if (profile is null) return;

        if (rows.Count == 0)
        {
            profile.AvgReliability = 0;
            profile.AvgSkillMatch = 0;
            profile.AvgSportsmanship = 0;
            profile.AvgCommunication = 0;
            profile.OverallRating = 0;
            profile.RatingCount = 0;
        }
        else
        {
            profile.AvgReliability = Math.Round(rows.Average(r => r.Reliability), 2);
            profile.AvgSkillMatch = Math.Round(rows.Average(r => r.SkillMatch), 2);
            profile.AvgSportsmanship = Math.Round(rows.Average(r => r.Sportsmanship), 2);
            profile.AvgCommunication = Math.Round(rows.Average(r => r.Communication), 2);
            profile.OverallRating = Math.Round(
                (profile.AvgReliability + profile.AvgSkillMatch + profile.AvgSportsmanship + profile.AvgCommunication) / 4.0, 2);
            profile.RatingCount = rows.Count;
        }

        await db.SaveChangesAsync(ct);
    }

    public static bool IsValidScore(int score) => score is >= 1 and <= 5;
}
