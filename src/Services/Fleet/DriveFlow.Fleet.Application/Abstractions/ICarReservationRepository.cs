using DriveFlow.Fleet.Domain;

namespace DriveFlow.Fleet.Application.Abstractions;

public interface ICarReservationRepository
{
    IQueryable<CarReservation> Query();

    Task<CarReservation?> GetByBookingIdAsync(Guid bookingId, CancellationToken cancellationToken);

    Task AddAsync(CarReservation reservation, CancellationToken cancellationToken);
}
