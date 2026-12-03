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

        if (!await db.Sports.AnyAsync(cancellationToken))
        {
            db.Sports.AddRange(SportSeed.GetSports());
            await db.SaveChangesAsync(cancellationToken);
            logger.LogInformation("Seeded sports (table tennis).");
        }

        await SeedWorldLocationsAsync(db, logger, cancellationToken);
        await MarkAdminProfilesAsync(db, config, logger, cancellationToken);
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
