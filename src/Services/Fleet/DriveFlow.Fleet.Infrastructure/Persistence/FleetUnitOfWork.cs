using DriveFlow.Fleet.Application.Abstractions;

namespace DriveFlow.Fleet.Infrastructure.Persistence;

public sealed class FleetUnitOfWork : IFleetUnitOfWork
{
    private readonly FleetDbContext _dbContext;

    public FleetUnitOfWork(FleetDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken)
    {
        return _dbContext.SaveChangesAsync(cancellationToken);
    }
}
