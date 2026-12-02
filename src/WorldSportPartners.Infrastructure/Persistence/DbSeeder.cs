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

        await SeedEuropeLocationsAsync(db, logger, cancellationToken);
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

    private static async Task SeedEuropeLocationsAsync(AppDbContext db, ILogger logger, CancellationToken ct)
    {
        var europe = LocationSeed.LoadEurope();
        var expected = europe.Locations.Count;
        var districtCount = await db.Locations.CountAsync(l => l.Level == 2, ct);
        var total = await db.Locations.CountAsync(ct);

        // Reseed when hierarchy incomplete or still on old world-only seed.
        if (districtCount > 0 && total >= expected)
        {
            logger.LogInformation(
                "Europe locations already seeded ({Countries} / {Cities} / {Districts}).",
                europe.Stats.Countries, europe.Stats.Cities, europe.Stats.Districts);
            return;
        }

        await db.UserProfiles.ExecuteUpdateAsync(
            s => s.SetProperty(p => p.LocationId, (Guid?)null), ct);
        await db.Locations.ExecuteDeleteAsync(ct);

        db.Locations.AddRange(europe.Locations.Select(row => new Location
        {
            Id = row.Id,
            ParentId = row.ParentId,
            Code = row.Code,
            NameEn = row.NameEn,
            NameTr = row.NameTr,
            Level = row.Level,
            IsActive = row.IsActive
        }));
        await db.SaveChangesAsync(ct);

        logger.LogInformation(
            "Seeded Europe locations: {Countries} countries, {Cities} cities, {Districts} districts (total {Total}).",
            europe.Stats.Countries, europe.Stats.Cities, europe.Stats.Districts, europe.Locations.Count);
    }
}
