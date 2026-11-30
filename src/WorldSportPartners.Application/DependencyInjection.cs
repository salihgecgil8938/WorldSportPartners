using Microsoft.Extensions.DependencyInjection;

namespace WorldSportPartners.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // MediatR / validators / use-cases will be registered here.
        return services;
    }
}
