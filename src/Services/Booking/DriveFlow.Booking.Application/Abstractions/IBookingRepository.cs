namespace DriveFlow.Booking.Application.Abstractions;

public interface IBookingRepository
{
    IQueryable<global::DriveFlow.Booking.Domain.Booking> Query();

    Task<global::DriveFlow.Booking.Domain.Booking?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task AddAsync(global::DriveFlow.Booking.Domain.Booking booking, CancellationToken cancellationToken);
}
