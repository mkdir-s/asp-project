using DriveFlow.Fleet.Domain;
using Microsoft.EntityFrameworkCore;

namespace DriveFlow.Fleet.Infrastructure.Persistence;

public sealed class FleetDbContext : DbContext
{
    public FleetDbContext(DbContextOptions<FleetDbContext> options)
        : base(options)
    {
    }

    public DbSet<Car> Cars => Set<Car>();

    public DbSet<CarReservation> Reservations => Set<CarReservation>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Car>(builder =>
        {
            builder.ToTable("cars");
            builder.HasKey(car => car.Id);
            builder.Property(car => car.Make).HasMaxLength(80).IsRequired();
            builder.Property(car => car.Model).HasMaxLength(80).IsRequired();
            builder.Property(car => car.Category).HasConversion<string>().HasMaxLength(32);
            builder.Property(car => car.DailyRate).HasPrecision(10, 2);
            builder.Property(car => car.Location).HasMaxLength(120).IsRequired();
            builder.Property(car => car.Transmission).HasConversion<string>().HasMaxLength(32);
            builder.Property(car => car.FuelType).HasConversion<string>().HasMaxLength(32);
            builder.Property(car => car.Status).HasConversion<string>().HasMaxLength(32);
            builder.HasMany(car => car.Reservations)
                .WithOne(reservation => reservation.Car)
                .HasForeignKey(reservation => reservation.CarId)
                .OnDelete(DeleteBehavior.Cascade);
            builder.HasIndex(car => new { car.Make, car.Model });
            builder.HasIndex(car => car.Location);
            builder.HasIndex(car => car.Category);
        });

        modelBuilder.Entity<CarReservation>(builder =>
        {
            builder.ToTable("car_reservations");
            builder.HasKey(reservation => reservation.Id);
            builder.Property(reservation => reservation.Status).HasConversion<string>().HasMaxLength(32);
            builder.HasIndex(reservation => reservation.BookingId).IsUnique();
            builder.HasIndex(reservation => new { reservation.CarId, reservation.PickupDate, reservation.ReturnDate });
        });
    }
}
