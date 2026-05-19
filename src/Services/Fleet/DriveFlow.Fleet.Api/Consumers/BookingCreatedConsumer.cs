using DriveFlow.Fleet.Application.Services;
using DriveFlow.Shared.Contracts;
using MassTransit;

namespace DriveFlow.Fleet.Api.Consumers;

public sealed class BookingCreatedConsumer : IConsumer<BookingCreatedIntegrationEvent>
{
    private readonly ICarService _carService;

    public BookingCreatedConsumer(ICarService carService)
    {
        _carService = carService;
    }

    public async Task Consume(ConsumeContext<BookingCreatedIntegrationEvent> context)
    {
        var message = context.Message;
        var result = await _carService.ReserveForBookingAsync(
            message.BookingId,
            message.CarId,
            message.PickupDate,
            message.ReturnDate,
            context.CancellationToken);

        if (result.Succeeded)
        {
            await context.Publish(
                new CarReservedIntegrationEvent(message.BookingId, message.CarId, DateTime.UtcNow),
                context.CancellationToken);
            return;
        }

        await context.Publish(
            new CarReservationFailedIntegrationEvent(
                message.BookingId,
                message.CarId,
                result.FailureReason ?? "Car reservation failed.",
                DateTime.UtcNow),
            context.CancellationToken);
    }
}
