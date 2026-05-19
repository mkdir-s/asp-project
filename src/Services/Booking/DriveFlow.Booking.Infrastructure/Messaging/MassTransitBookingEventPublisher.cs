using DriveFlow.Booking.Application.Abstractions;
using DriveFlow.Shared.Contracts;
using MassTransit;

namespace DriveFlow.Booking.Infrastructure.Messaging;

public sealed class MassTransitBookingEventPublisher : IBookingEventPublisher
{
    private readonly IPublishEndpoint _publishEndpoint;

    public MassTransitBookingEventPublisher(IPublishEndpoint publishEndpoint)
    {
        _publishEndpoint = publishEndpoint;
    }

    public Task PublishBookingCreatedAsync(global::DriveFlow.Booking.Domain.Booking booking, CancellationToken cancellationToken)
    {
        return _publishEndpoint.Publish(
            new BookingCreatedIntegrationEvent(
                booking.Id,
                booking.UserId,
                booking.CarId,
                booking.PickupDate,
                booking.ReturnDate,
                DateTime.UtcNow),
            cancellationToken);
    }

    public Task PublishBookingCancelledAsync(global::DriveFlow.Booking.Domain.Booking booking, CancellationToken cancellationToken)
    {
        return _publishEndpoint.Publish(
            new BookingCancelledIntegrationEvent(
                booking.Id,
                booking.UserId,
                booking.CarId,
                DateTime.UtcNow),
            cancellationToken);
    }
}
