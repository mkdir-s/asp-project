using DriveFlow.Booking.Application.Services;
using DriveFlow.Shared.Contracts;
using MassTransit;

namespace DriveFlow.Booking.Api.Consumers;

public sealed class CarReservedConsumer : IConsumer<CarReservedIntegrationEvent>
{
    private readonly IBookingService _bookingService;

    public CarReservedConsumer(IBookingService bookingService)
    {
        _bookingService = bookingService;
    }

    public Task Consume(ConsumeContext<CarReservedIntegrationEvent> context)
    {
        return _bookingService.ConfirmReservationAsync(context.Message.BookingId, context.CancellationToken);
    }
}
