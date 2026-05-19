using DriveFlow.Booking.Application.Abstractions;
using DriveFlow.Booking.Infrastructure.External;
using DriveFlow.Booking.Infrastructure.Messaging;
using DriveFlow.Booking.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DriveFlow.Booking.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddBookingInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<BookingDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("Database")));

        services.AddHttpClient<ICarCatalogClient, FleetCatalogClient>(client =>
        {
            var baseUrl = configuration["FleetService:BaseUrl"] ?? "http://localhost:5001";
            client.BaseAddress = new Uri(baseUrl);
        });

        services.AddScoped<IBookingRepository, BookingRepository>();
        services.AddScoped<IBookingUnitOfWork, BookingUnitOfWork>();
        services.AddScoped<IBookingEventPublisher, MassTransitBookingEventPublisher>();
        services.AddSingleton<IClock, SystemClock>();

        return services;
    }
}
