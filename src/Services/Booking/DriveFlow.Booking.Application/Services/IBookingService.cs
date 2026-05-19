using DriveFlow.Booking.Application.Models;

namespace DriveFlow.Booking.Application.Services;

public interface IBookingService
{
    Task<BookingDto> CreateAsync(CreateBookingCommand command, CancellationToken cancellationToken);

    Task<IReadOnlyCollection<BookingDto>> GetAllAsync(CancellationToken cancellationToken);

    Task<IReadOnlyCollection<BookingDto>> GetForUserAsync(Guid userId, CancellationToken cancellationToken);

    Task<BookingDto?> GetByIdAsync(Guid id, Guid requesterId, bool isAdmin, CancellationToken cancellationToken);

    Task<BookingDto?> CancelAsync(Guid id, Guid requesterId, bool isAdmin, CancellationToken cancellationToken);

    Task ConfirmReservationAsync(Guid bookingId, CancellationToken cancellationToken);

    Task RejectReservationAsync(Guid bookingId, string reason, CancellationToken cancellationToken);
}
