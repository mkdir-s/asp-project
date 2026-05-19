using DriveFlow.Booking.Application.Abstractions;

namespace DriveFlow.Booking.Infrastructure.Persistence;

public sealed class BookingUnitOfWork : IBookingUnitOfWork
{
    private readonly BookingDbContext _dbContext;

    public BookingUnitOfWork(BookingDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken)
    {
        return _dbContext.SaveChangesAsync(cancellationToken);
    }
}
