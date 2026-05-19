using DriveFlow.Booking.Application.Services;
using DriveFlow.Shared.Contracts;
using MassTransit;

namespace DriveFlow.Booking.Api.Consumers;

public sealed class CarReservationFailedConsumer : IConsumer<CarReservationFailedIntegrationEvent>
{
    private readonly IBookingService _bookingService;

    public CarReservationFailedConsumer(IBookingService bookingService)
    {
        _bookingService = bookingService;
    }

    public Task Consume(ConsumeContext<CarReservationFailedIntegrationEvent> context)
    {
        return _bookingService.RejectReservationAsync(
            context.Message.BookingId,
            context.Message.Reason,
            context.CancellationToken);
    }
}
