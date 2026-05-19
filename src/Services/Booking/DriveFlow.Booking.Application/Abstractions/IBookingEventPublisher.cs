namespace DriveFlow.Booking.Application.Abstractions;

public interface IBookingEventPublisher
{
    Task PublishBookingCreatedAsync(global::DriveFlow.Booking.Domain.Booking booking, CancellationToken cancellationToken);

    Task PublishBookingCancelledAsync(global::DriveFlow.Booking.Domain.Booking booking, CancellationToken cancellationToken);
}
