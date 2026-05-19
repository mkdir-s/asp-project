using DriveFlow.Fleet.Application.Models;

namespace DriveFlow.Fleet.Application.Services;

public interface ICarService
{
    Task<CarDto> CreateAsync(CreateCarRequest request, CancellationToken cancellationToken);

    Task<CarDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<PagedResult<CarDto>> SearchAsync(CarSearchQuery query, CancellationToken cancellationToken);

    Task<CarDto?> UpdateAsync(Guid id, UpdateCarRequest request, CancellationToken cancellationToken);

    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken);

    Task<ReserveCarResult> ReserveForBookingAsync(
        Guid bookingId,
        Guid carId,
        DateOnly pickupDate,
        DateOnly returnDate,
        CancellationToken cancellationToken);

    Task ReleaseForBookingAsync(Guid bookingId, CancellationToken cancellationToken);
}
