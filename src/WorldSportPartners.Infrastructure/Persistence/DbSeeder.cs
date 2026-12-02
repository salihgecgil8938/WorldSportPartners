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
        var countryCount = await db.Locations.CountAsync(l => l.Level == 0, ct);
        var total = await db.Locations.CountAsync(ct);

        // Reseed when still on Europe-only (or smaller) seed.
        if (countryCount >= world.Stats.Countries && total >= expected)
        {
            logger.LogInformation(
                "World locations already seeded ({Countries} / {Cities} / {Districts}).",
                world.Stats.Countries, world.Stats.Cities, world.Stats.Districts);
            return;
        }

        await db.UserProfiles.ExecuteUpdateAsync(
            s => s.SetProperty(p => p.LocationId, (Guid?)null), ct);
        await db.TrainingSessions.ExecuteUpdateAsync(
            s => s.SetProperty(p => p.LocationId, (Guid?)null), ct);
        await db.UserLocationAvailabilities.ExecuteDeleteAsync(ct);
        // Self-FK RESTRICT: remove deepest nodes first.
        await db.Locations.Where(l => l.Level == 2).ExecuteDeleteAsync(ct);
        await db.Locations.Where(l => l.Level == 1).ExecuteDeleteAsync(ct);
        await db.Locations.Where(l => l.Level == 0).ExecuteDeleteAsync(ct);

        // Batch insert for large world dataset.
        const int batchSize = 2000;
        for (var i = 0; i < world.Locations.Count; i += batchSize)
        {
            var batch = world.Locations.Skip(i).Take(batchSize).Select(row => new Location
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
            "Seeded world locations: {Countries} countries, {Cities} cities, {Districts} districts (total {Total}).",
            world.Stats.Countries, world.Stats.Cities, world.Stats.Districts, world.Locations.Count);
    }
}
