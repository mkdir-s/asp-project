using Microsoft.EntityFrameworkCore;

namespace DriveFlow.Booking.Infrastructure.Persistence;

public sealed class BookingDbContext : DbContext
{
    public BookingDbContext(DbContextOptions<BookingDbContext> options)
        : base(options)
    {
    }

    public DbSet<global::DriveFlow.Booking.Domain.Booking> Bookings => Set<global::DriveFlow.Booking.Domain.Booking>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<global::DriveFlow.Booking.Domain.Booking>(builder =>
        {
            builder.ToTable("bookings");
            builder.HasKey(booking => booking.Id);
            builder.Property(booking => booking.DailyRate).HasPrecision(10, 2);
            builder.Property(booking => booking.TotalPrice).HasPrecision(10, 2);
            builder.Property(booking => booking.Status).HasConversion<string>().HasMaxLength(32);
            builder.Property(booking => booking.FailureReason).HasMaxLength(500);
            builder.HasIndex(booking => booking.UserId);
            builder.HasIndex(booking => new { booking.CarId, booking.PickupDate, booking.ReturnDate });
        });
    }
}
