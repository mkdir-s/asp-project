using DriveFlow.Fleet.Application.Abstractions;
using DriveFlow.Fleet.Domain;
using Microsoft.EntityFrameworkCore;

namespace DriveFlow.Fleet.Infrastructure.Persistence;

public sealed class CarReservationRepository : ICarReservationRepository
{
    private readonly FleetDbContext _dbContext;

    public CarReservationRepository(FleetDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public IQueryable<CarReservation> Query()
    {
        return _dbContext.Reservations.AsNoTracking();
    }

    public Task<CarReservation?> GetByBookingIdAsync(Guid bookingId, CancellationToken cancellationToken)
    {
        return _dbContext.Reservations.FirstOrDefaultAsync(reservation => reservation.BookingId == bookingId, cancellationToken);
    }

    public Task AddAsync(CarReservation reservation, CancellationToken cancellationToken)
    {
        return _dbContext.Reservations.AddAsync(reservation, cancellationToken).AsTask();
    }
}
