namespace DriveFlow.Booking.Application.Abstractions;

public interface IClock
{
    DateTime UtcNow { get; }
}
