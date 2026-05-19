using DriveFlow.Booking.Application.Abstractions;

namespace DriveFlow.Booking.Infrastructure;

public sealed class SystemClock : IClock
{
    public DateTime UtcNow => DateTime.UtcNow;
}
