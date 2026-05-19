using DriveFlow.Booking.Application.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace DriveFlow.Booking.Infrastructure.Persistence;

public sealed class BookingRepository : IBookingRepository
{
    private readonly BookingDbContext _dbContext;

    public BookingRepository(BookingDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public IQueryable<global::DriveFlow.Booking.Domain.Booking> Query()
    {
        return _dbContext.Bookings.AsNoTracking();
    }

    public Task<global::DriveFlow.Booking.Domain.Booking?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return _dbContext.Bookings.FirstOrDefaultAsync(booking => booking.Id == id, cancellationToken);
    }

    public Task AddAsync(global::DriveFlow.Booking.Domain.Booking booking, CancellationToken cancellationToken)
    {
        return _dbContext.Bookings.AddAsync(booking, cancellationToken).AsTask();
    }
}
