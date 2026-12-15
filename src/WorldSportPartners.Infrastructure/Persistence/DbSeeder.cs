using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using WorldSportPartners.Domain.Entities;

namespace WorldSportPartners.Infrastructure.Persistence;

public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var config = scope.ServiceProvider.GetRequiredService<IConfiguration>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("DbSeeder");

        await db.Database.MigrateAsync(cancellationToken);
        await EnsureIsBotColumnAsync(db, logger, cancellationToken);

        if (!await db.Sports.AnyAsync(cancellationToken))
        {
            db.Sports.AddRange(SportSeed.GetSports());
            await db.SaveChangesAsync(cancellationToken);
            logger.LogInformation("Seeded sports (table tennis).");
        }

        await SeedWorldLocationsAsync(db, logger, cancellationToken);
        await MarkAdminProfilesAsync(db, config, logger, cancellationToken);
        await EnsureExistingUsersAreAthletesAsync(db, logger, cancellationToken);
        await SeedDemoCoachesAsync(db, logger, cancellationToken);
        await SeedBotWorldAsync(db, logger, cancellationToken);
    }

    /// <summary>Backfill: every non-admin profile without a role becomes athlete.</summary>

    /// <summary>Idempotent column ensure for environments where the IsBot migration was applied via raw SQL.</summary>
    private static async Task EnsureIsBotColumnAsync(AppDbContext db, ILogger logger, CancellationToken ct)
    {
        try
        {
            await db.Database.ExecuteSqlRawAsync(
                """
                ALTER TABLE user_profiles ADD COLUMN IF NOT EXISTS "IsBot" boolean NOT NULL DEFAULT FALSE;
                CREATE INDEX IF NOT EXISTS "IX_user_profiles_IsBot" ON user_profiles ("IsBot");
                """, ct);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "EnsureIsBotColumn skipped/failed");
        }
    }

    private static async Task EnsureExistingUsersAreAthletesAsync(AppDbContext db, ILogger logger, CancellationToken ct)
    {
        var updated = await db.UserProfiles
            .Where(p => !p.IsAdmin && !p.IsCoach && !p.IsAthlete)
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.IsAthlete, true), ct);
        if (updated > 0)
            logger.LogInformation("Backfilled {Count} profile(s) as athlete.", updated);
    }

    private static async Task SeedDemoCoachesAsync(AppDbContext db, ILogger logger, CancellationToken ct)
    {
        var sportId = SportSeed.TableTennisId;
        if (!await db.Sports.AnyAsync(s => s.Id == sportId, ct))
            return;

        var istanbulId = Guid.Parse("49923ec7-b177-5c8a-8a84-75059515d174");
        var berlinId = Guid.Parse("f17a50f3-ad88-50b1-855e-acbf2e8b11d0");
        var nycId = Guid.Parse("782ad190-9f2a-5653-9b17-87f1a095a1f0");

        var demos = new (Guid Id, string Identity, string Email, string Name, Guid LocationId, string About,
            int CoachYear, int? AthleteYear, decimal? Rate, string Currency, bool IsAthlete, string Level, string Club)[]
        {
            (Guid.Parse("a1111111-c0a0-4000-8000-000000000001"), "seed-coach-ayse-istanbul", "coach.ayse@ttc.demo",
                "Ayşe Kaya", istanbulId,
                "Former national youth coach. Focus on footwork, serve receive, and match temperament for intermediate players.",
                2012, 1998, 450m, "TRY", true, "advanced", "Beşiktaş TT"),
            (Guid.Parse("a1111111-c0a0-4000-8000-000000000002"), "seed-coach-lukas-berlin", "coach.lukas@ttc.demo",
                "Lukas Weber", berlinId,
                "Club coach specializing in beginners and returning adults. Calm multi-ball drills and tournament prep.",
                2016, null, 35m, "EUR", false, "advanced", "Berlin Spin Club"),
            (Guid.Parse("a1111111-c0a0-4000-8000-000000000003"), "seed-coach-maya-nyc", "coach.maya@ttc.demo",
                "Maya Chen", nycId,
                "USATT coach. Loop technique, multiball intensity, and mental routines for competitive juniors and adults.",
                2010, 1995, 55m, "USD", true, "advanced", "NYC Table Tennis Academy")
        };

        var demoIds = demos.Select(d => d.Id).ToList();
        var existing = (await db.UserProfiles.AsNoTracking()
            .Where(p => demoIds.Contains(p.Id))
            .Select(p => p.Id)
            .ToListAsync(ct)).ToHashSet();

        var added = 0;
        foreach (var d in demos)
        {
            if (existing.Contains(d.Id)) continue;
            if (!await db.Locations.AnyAsync(l => l.Id == d.LocationId, ct)) continue;

            var profile = new UserProfile
            {
                Id = d.Id,
                IdentityUserId = d.Identity,
                Email = d.Email,
                DisplayName = d.Name,
                LocationId = d.LocationId,
                AboutText = d.About,
                IsCoach = true,
                IsAthlete = d.IsAthlete,
                CoachStartYear = d.CoachYear,
                AthleteStartYear = d.AthleteYear,
                CoachHourlyRate = d.Rate,
                CoachHourlyCurrency = d.Currency,
                PreferredVenue = d.Club,
                IsActive = true,
                IsAdmin = false,
                IsBot = true,
                CreatedAt = DateTimeOffset.UtcNow,
                PrivacyConsentAt = DateTimeOffset.UtcNow,
                MessagingRulesConsentAt = DateTimeOffset.UtcNow,
                ConsentVersion = "2026-12-02"
            };
            db.UserProfiles.Add(profile);
            db.SportProfiles.Add(new SportProfile
            {
                Id = Guid.NewGuid(),
                UserProfileId = d.Id,
                SportId = sportId,
                Level = d.Level,
                Club = d.Club,
                Availability = "Evenings & weekends"
            });
            added++;
        }

        if (added > 0)
        {
            await db.SaveChangesAsync(ct);
            logger.LogInformation("Seeded {Count} demo coach profile(s).", added);
        }

        var marked = await db.UserProfiles
            .Where(p => demoIds.Contains(p.Id) && !p.IsBot)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.IsBot, true), ct);
        if (marked > 0)
            logger.LogInformation("Marked {Count} demo coach(es) as bot.", marked);
    }


    private static async Task SeedBotWorldAsync(AppDbContext db, ILogger logger, CancellationToken ct)
    {
        var sportId = SportSeed.TableTennisId;
        if (!await db.Sports.AnyAsync(s => s.Id == sportId, ct))
            return;

        var bots = BotWorldSeed.All;
        var ids = bots.Select(b => b.Id).ToList();
        var existing = (await db.UserProfiles.AsNoTracking()
            .Where(p => ids.Contains(p.Id) || p.IsBot || p.IdentityUserId.StartsWith(BotWorldSeed.IdentityPrefix))
            .Select(p => p.Id)
            .ToListAsync(ct)).ToHashSet();

        var now = DateTimeOffset.UtcNow;
        var added = 0;
        foreach (var b in bots)
        {
            if (existing.Contains(b.Id)) continue;
            if (!await db.Locations.AnyAsync(l => l.Id == b.LocationId, ct)) continue;

            db.UserProfiles.Add(new UserProfile
            {
                Id = b.Id,
                IdentityUserId = b.IdentityUserId,
                Email = b.Email,
                DisplayName = b.DisplayName,
                LocationId = b.LocationId,
                AboutText = b.AboutText,
                PreferredVenue = b.PreferredVenue,
                IsAthlete = b.IsAthlete,
                IsCoach = b.IsCoach,
                AthleteStartYear = b.AthleteStartYear,
                CoachStartYear = b.CoachStartYear,
                CoachHourlyRate = b.CoachHourlyRate,
                CoachHourlyCurrency = b.CoachHourlyCurrency,
                OverallRating = b.OverallRating,
                RatingCount = b.RatingCount,
                AvgReliability = b.RatingCount > 0 ? b.OverallRating : 0,
                AvgSkillMatch = b.RatingCount > 0 ? b.OverallRating : 0,
                AvgSportsmanship = b.RatingCount > 0 ? b.OverallRating : 0,
                AvgCommunication = b.RatingCount > 0 ? b.OverallRating : 0,
                IsActive = true,
                IsAdmin = false,
                IsBot = true,
                CreatedAt = now.AddDays(-b.DaysAgoJoined),
                PrivacyConsentAt = now.AddDays(-b.DaysAgoJoined),
                MessagingRulesConsentAt = now.AddDays(-b.DaysAgoJoined),
                ConsentVersion = "2026-12-02"
            });
            db.SportProfiles.Add(new SportProfile
            {
                Id = Guid.NewGuid(),
                UserProfileId = b.Id,
                SportId = sportId,
                Level = b.Level,
                Club = b.Club,
                Availability = b.Availability
            });
            added++;
        }

        if (added > 0)
        {
            await db.SaveChangesAsync(ct);
            logger.LogInformation("Seeded {Count} worldwide bot profile(s).", added);
        }
        else
        {
            logger.LogInformation("Worldwide bot profiles already present ({Total} defined).", bots.Count);
        }
    }

    private static async Task MarkAdminProfilesAsync(
        AppDbContext db,
        IConfiguration config,
        ILogger logger,
        CancellationToken ct)
    {
        var adminEmail = (config["Seed:AdminEmail"] ?? "admin@worldsportpartners.local")
            .Trim()
            .ToLowerInvariant();

        var updated = await db.UserProfiles
            .Where(p => p.Email == adminEmail && !p.IsAdmin)
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.IsAdmin, true), ct);

        if (updated > 0)
            logger.LogInformation("Marked {Count} profile(s) as admin for {Email}.", updated, adminEmail);
    }

    private static async Task SeedWorldLocationsAsync(AppDbContext db, ILogger logger, CancellationToken ct)
    {
        var world = LocationSeed.LoadWorld();
        var expected = world.Locations.Count;

        // Drop legacy district (level 2) nodes — city-only model.
        await RemoveDistrictsAsync(db, logger, ct);

        var countryCount = await db.Locations.CountAsync(l => l.Level == 0, ct);
        var cityCount = await db.Locations.CountAsync(l => l.Level == 1, ct);
        var total = await db.Locations.CountAsync(ct);

        if (countryCount >= world.Stats.Countries
            && cityCount >= world.Stats.Cities
            && total >= expected)
        {
            logger.LogInformation(
                "World locations already seeded ({Countries} countries / {Cities} cities).",
                world.Stats.Countries, world.Stats.Cities);
            return;
        }

        await db.UserProfiles.ExecuteUpdateAsync(
            s => s.SetProperty(p => p.LocationId, (Guid?)null), ct);
        await db.TrainingSessions.ExecuteUpdateAsync(
            s => s.SetProperty(p => p.LocationId, (Guid?)null), ct);
        await db.UserLocationAvailabilities.ExecuteDeleteAsync(ct);
        // Self-FK RESTRICT: remove deepest nodes first.
        await db.Locations.Where(l => l.Level >= 2).ExecuteDeleteAsync(ct);
        await db.Locations.Where(l => l.Level == 1).ExecuteDeleteAsync(ct);
        await db.Locations.Where(l => l.Level == 0).ExecuteDeleteAsync(ct);

        const int batchSize = 2000;
        for (var i = 0; i < world.Locations.Count; i += batchSize)
        {
            var batch = world.Locations.Skip(i).Take(batchSize)
                .Where(row => row.Level is 0 or 1)
                .Select(row => new Location
                {
                    Id = row.Id,
                    ParentId = row.ParentId,
                    Code = row.Code,
                    NameEn = row.NameEn,
                    NameTr = row.NameTr,
                    Level = row.Level,
                    IsActive = row.IsActive
                });
            db.Locations.AddRange(batch);
            await db.SaveChangesAsync(ct);
            db.ChangeTracker.Clear();
        }

        logger.LogInformation(
            "Seeded world locations: {Countries} countries, {Cities} cities (total {Total}).",
            world.Stats.Countries, world.Stats.Cities, world.Locations.Count);
    }

    /// <summary>
    /// Remap profile/session/availability FKs from districts to their parent city, then delete districts.
    /// </summary>
    private static async Task RemoveDistrictsAsync(AppDbContext db, ILogger logger, CancellationToken ct)
    {
        var districts = await db.Locations.AsNoTracking()
            .Where(l => l.Level == 2)
            .Select(l => new { l.Id, l.ParentId })
            .ToListAsync(ct);
        if (districts.Count == 0) return;

        var map = districts
            .Where(d => d.ParentId.HasValue)
            .ToDictionary(d => d.Id, d => d.ParentId!.Value);

        foreach (var (districtId, cityId) in map)
        {
            await db.UserProfiles
                .Where(p => p.LocationId == districtId)
                .ExecuteUpdateAsync(s => s.SetProperty(p => p.LocationId, cityId), ct);
            await db.TrainingSessions
                .Where(t => t.LocationId == districtId)
                .ExecuteUpdateAsync(s => s.SetProperty(t => t.LocationId, cityId), ct);
            await db.UserLocationAvailabilities
                .Where(a => a.LocationId == districtId)
                .ExecuteUpdateAsync(s => s.SetProperty(a => a.LocationId, cityId), ct);
        }

        // Orphan districts (no parent): clear FKs then delete.
        var orphanIds = districts.Where(d => !d.ParentId.HasValue).Select(d => d.Id).ToList();
        if (orphanIds.Count > 0)
        {
            await db.UserProfiles
                .Where(p => p.LocationId != null && orphanIds.Contains(p.LocationId.Value))
                .ExecuteUpdateAsync(s => s.SetProperty(p => p.LocationId, (Guid?)null), ct);
            await db.TrainingSessions
                .Where(t => t.LocationId != null && orphanIds.Contains(t.LocationId.Value))
                .ExecuteUpdateAsync(s => s.SetProperty(t => t.LocationId, (Guid?)null), ct);
            await db.UserLocationAvailabilities
                .Where(a => orphanIds.Contains(a.LocationId))
                .ExecuteDeleteAsync(ct);
        }

        var removed = await db.Locations.Where(l => l.Level == 2).ExecuteDeleteAsync(ct);
        logger.LogInformation("Removed {Count} district location(s); remapped FKs to parent cities.", removed);
    }
}
