using DriveFlow.Fleet.Application.Abstractions;
using DriveFlow.Fleet.Domain;
using Microsoft.EntityFrameworkCore;

namespace DriveFlow.Fleet.Infrastructure.Persistence;

public sealed class CarRepository : ICarRepository
{
    private readonly FleetDbContext _dbContext;

    public CarRepository(FleetDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public IQueryable<Car> Query()
    {
        return _dbContext.Cars.AsNoTracking();
    }

    public Task<Car?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return _dbContext.Cars.FirstOrDefaultAsync(car => car.Id == id, cancellationToken);
    }

    public Task AddAsync(Car car, CancellationToken cancellationToken)
    {
        return _dbContext.Cars.AddAsync(car, cancellationToken).AsTask();
    }

    public void Remove(Car car)
    {
        _dbContext.Cars.Remove(car);
    }
}
