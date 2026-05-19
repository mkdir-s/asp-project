using DriveFlow.Booking.Application.Models;

namespace DriveFlow.Booking.Application.Abstractions;

public interface ICarCatalogClient
{
    Task<CarQuote?> GetCarQuoteAsync(Guid carId, CancellationToken cancellationToken);
}
