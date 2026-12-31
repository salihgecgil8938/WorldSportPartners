using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using WorldSportPartners.Infrastructure.Persistence;

namespace WorldSportPartners.Infrastructure.DependencyInjection;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = PostgresConnection.Normalize(
            configuration.GetConnectionString("Default"),
            "Host=localhost;Port=5432;Database=worldsportpartners;Username=postgres;Password=postgres");

        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(connectionString));

        return services;
    }
}
