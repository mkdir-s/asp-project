using DriveFlow.Fleet.Application.Services;
using DriveFlow.Shared.Contracts;
using MassTransit;

namespace DriveFlow.Fleet.Api.Consumers;

public sealed class BookingCancelledConsumer : IConsumer<BookingCancelledIntegrationEvent>
{
    private readonly ICarService _carService;

    public BookingCancelledConsumer(ICarService carService)
    {
        _carService = carService;
    }

    public Task Consume(ConsumeContext<BookingCancelledIntegrationEvent> context)
    {
        return _carService.ReleaseForBookingAsync(context.Message.BookingId, context.CancellationToken);
    }
}
