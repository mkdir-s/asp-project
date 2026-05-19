using DriveFlow.Fleet.Domain;
using DriveFlow.Fleet.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DriveFlow.Fleet.Api;

public static class FleetSeedData
{
    public static async Task SeedAsync(FleetDbContext dbContext)
    {
        if (await dbContext.Cars.AnyAsync())
        {
            return;
        }

        var cars = new[]
        {
            Car.Create("Toyota", "Corolla", 2023, CarCategory.Economy, 45m, "Almaty Airport", 5, TransmissionType.Automatic, FuelType.Petrol, 10_500),
            Car.Create("Hyundai", "Tucson", 2024, CarCategory.Suv, 79m, "Almaty Downtown", 5, TransmissionType.Automatic, FuelType.Hybrid, 4_000),
            Car.Create("Mercedes-Benz", "E-Class", 2022, CarCategory.Premium, 135m, "Astana Airport", 5, TransmissionType.Automatic, FuelType.Petrol, 18_000),
            Car.Create("Volkswagen", "Caravelle", 2021, CarCategory.Van, 110m, "Almaty Downtown", 8, TransmissionType.Automatic, FuelType.Diesel, 32_000),
            Car.Create("Nissan", "Leaf", 2023, CarCategory.Compact, 62m, "Astana Downtown", 5, TransmissionType.Automatic, FuelType.Electric, 7_300)
        };

        await dbContext.Cars.AddRangeAsync(cars);
        await dbContext.SaveChangesAsync();
    }
}
