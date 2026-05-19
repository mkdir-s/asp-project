using DriveFlow.Fleet.Domain;

namespace DriveFlow.Fleet.Application.Abstractions;

public interface ICarRepository
{
    IQueryable<Car> Query();

    Task<Car?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task AddAsync(Car car, CancellationToken cancellationToken);

    void Remove(Car car);
}
