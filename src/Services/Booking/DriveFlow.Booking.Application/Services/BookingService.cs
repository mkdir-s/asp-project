using DriveFlow.Booking.Application.Abstractions;
using DriveFlow.Booking.Application.Models;
using DriveFlow.Booking.Domain;

namespace DriveFlow.Booking.Application.Services;

public sealed class BookingService : IBookingService
{
    private readonly IBookingRepository _bookings;
    private readonly IBookingUnitOfWork _unitOfWork;
    private readonly IBookingEventPublisher _eventPublisher;
    private readonly ICarCatalogClient _carCatalogClient;
    private readonly IClock _clock;

    public BookingService(
        IBookingRepository bookings,
        IBookingUnitOfWork unitOfWork,
        IBookingEventPublisher eventPublisher,
        ICarCatalogClient carCatalogClient,
        IClock clock)
    {
        _bookings = bookings;
        _unitOfWork = unitOfWork;
        _eventPublisher = eventPublisher;
        _carCatalogClient = carCatalogClient;
        _clock = clock;
    }

    public async Task<BookingDto> CreateAsync(CreateBookingCommand command, CancellationToken cancellationToken)
    {
        var quote = await _carCatalogClient.GetCarQuoteAsync(command.CarId, cancellationToken);
        if (quote is null)
        {
            throw new InvalidOperationException("Car was not found in fleet catalog.");
        }

        if (!string.Equals(quote.Status, "Available", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException($"Car is not available. Current status: {quote.Status}.");
        }

        var hasOverlap = _bookings.Query()
            .Any(booking =>
                booking.CarId == command.CarId &&
                booking.Status != BookingStatus.Cancelled &&
                booking.Status != BookingStatus.Rejected &&
                booking.PickupDate < command.ReturnDate &&
                command.PickupDate < booking.ReturnDate);

        if (hasOverlap)
        {
            throw new InvalidOperationException("There is already an active booking for this car and date range.");
        }

        var bookingToCreate = global::DriveFlow.Booking.Domain.Booking.Create(
            command.UserId,
            command.CarId,
            command.PickupDate,
            command.ReturnDate,
            quote.DailyRate,
            _clock.UtcNow);

        await _bookings.AddAsync(bookingToCreate, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _eventPublisher.PublishBookingCreatedAsync(bookingToCreate, cancellationToken);

        return ToDto(bookingToCreate);
    }

    public Task<IReadOnlyCollection<BookingDto>> GetAllAsync(CancellationToken cancellationToken)
    {
        var items = _bookings.Query()
            .OrderByDescending(booking => booking.CreatedAtUtc)
            .AsEnumerable()
            .Select(ToDto)
            .ToArray();

        return Task.FromResult<IReadOnlyCollection<BookingDto>>(items);
    }

    public Task<IReadOnlyCollection<BookingDto>> GetForUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        var items = _bookings.Query()
            .Where(booking => booking.UserId == userId)
            .OrderByDescending(booking => booking.CreatedAtUtc)
            .AsEnumerable()
            .Select(ToDto)
            .ToArray();

        return Task.FromResult<IReadOnlyCollection<BookingDto>>(items);
    }

    public async Task<BookingDto?> GetByIdAsync(Guid id, Guid requesterId, bool isAdmin, CancellationToken cancellationToken)
    {
        var booking = await _bookings.GetByIdAsync(id, cancellationToken);
        if (booking is null)
        {
            return null;
        }

        if (!isAdmin && !booking.BelongsTo(requesterId))
        {
            throw new UnauthorizedAccessException("Users can access only their own bookings.");
        }

        return ToDto(booking);
    }

    public async Task<BookingDto?> CancelAsync(Guid id, Guid requesterId, bool isAdmin, CancellationToken cancellationToken)
    {
        var booking = await _bookings.GetByIdAsync(id, cancellationToken);
        if (booking is null)
        {
            return null;
        }

        if (!isAdmin && !booking.BelongsTo(requesterId))
        {
            throw new UnauthorizedAccessException("Users can cancel only their own bookings.");
        }

        booking.Cancel(_clock.UtcNow);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _eventPublisher.PublishBookingCancelledAsync(booking, cancellationToken);

        return ToDto(booking);
    }

    public async Task ConfirmReservationAsync(Guid bookingId, CancellationToken cancellationToken)
    {
        var booking = await _bookings.GetByIdAsync(bookingId, cancellationToken);
        if (booking is null)
        {
            return;
        }

        if (booking.Status != BookingStatus.Pending)
        {
            return;
        }

        booking.Confirm(_clock.UtcNow);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task RejectReservationAsync(Guid bookingId, string reason, CancellationToken cancellationToken)
    {
        var booking = await _bookings.GetByIdAsync(bookingId, cancellationToken);
        if (booking is null)
        {
            return;
        }

        if (booking.Status != BookingStatus.Pending)
        {
            return;
        }

        booking.Reject(reason);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private static BookingDto ToDto(global::DriveFlow.Booking.Domain.Booking booking)
    {
        return new BookingDto(
            booking.Id,
            booking.UserId,
            booking.CarId,
            booking.PickupDate,
            booking.ReturnDate,
            booking.DailyRate,
            booking.TotalPrice,
            booking.Status,
            booking.FailureReason,
            booking.CreatedAtUtc,
            booking.ConfirmedAtUtc,
            booking.CancelledAtUtc);
    }
}
