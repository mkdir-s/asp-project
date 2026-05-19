namespace DriveFlow.Fleet.Application.Abstractions;

public interface IFleetUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}
