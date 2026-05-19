namespace DriveFlow.Booking.Application.Models;

public sealed record CreateBookingCommand(Guid UserId, Guid CarId, DateOnly PickupDate, DateOnly ReturnDate);
