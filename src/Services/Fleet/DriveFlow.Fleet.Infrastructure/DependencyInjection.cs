using DriveFlow.Fleet.Application.Abstractions;
using DriveFlow.Fleet.Infrastructure.Caching;
using DriveFlow.Fleet.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DriveFlow.Fleet.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddFleetInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<FleetDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("Database")));

        services.AddStackExchangeRedisCache(options =>
        {
            options.Configuration = configuration.GetConnectionString("Redis");
            options.InstanceName = "driveflow:fleet:";
        });

        services.AddScoped<ICarRepository, CarRepository>();
        services.AddScoped<ICarReservationRepository, CarReservationRepository>();
        services.AddScoped<IFleetUnitOfWork, FleetUnitOfWork>();
        services.AddSingleton<ICarCache, RedisCarCache>();

        return services;
    }
}
