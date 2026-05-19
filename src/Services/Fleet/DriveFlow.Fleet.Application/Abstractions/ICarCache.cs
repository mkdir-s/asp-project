using DriveFlow.Fleet.Application.Models;

namespace DriveFlow.Fleet.Application.Abstractions;

public interface ICarCache
{
    Task<CarDto?> GetCarAsync(Guid carId, CancellationToken cancellationToken);

    Task SetCarAsync(CarDto car, CancellationToken cancellationToken);

    Task RemoveCarAsync(Guid carId, CancellationToken cancellationToken);

    Task<PagedResult<CarDto>?> GetSearchAsync(string key, CancellationToken cancellationToken);

    Task SetSearchAsync(string key, PagedResult<CarDto> result, CancellationToken cancellationToken);

    Task ClearSearchAsync(CancellationToken cancellationToken);
}
