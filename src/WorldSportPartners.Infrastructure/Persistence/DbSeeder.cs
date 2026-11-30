using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace WorldSportPartners.Infrastructure.Persistence;

public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("DbSeeder");

        await db.Database.MigrateAsync(cancellationToken);

        if (!await db.Sports.AnyAsync(cancellationToken))
        {
            db.Sports.AddRange(SportSeed.GetSports());
            logger.LogInformation("Seeded sports (table tennis).");
        }

        if (!await db.Locations.AnyAsync(x => x.Level == 0, cancellationToken))
        {
            db.Locations.AddRange(LocationSeed.GetCountries());
            logger.LogInformation("Seeded {Count} countries.", LocationSeed.GetCountries().Count);
        }

        if (!await db.Locations.AnyAsync(x => x.Level > 0, cancellationToken))
        {
            db.Locations.AddRange(LocationSeed.GetSampleSubLocations());
            logger.LogInformation("Seeded sample sub-locations.");
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}
