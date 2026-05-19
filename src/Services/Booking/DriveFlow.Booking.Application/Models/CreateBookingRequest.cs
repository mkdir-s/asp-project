namespace DriveFlow.Booking.Application.Models;

public sealed record CreateBookingRequest(Guid CarId, DateOnly PickupDate, DateOnly ReturnDate);
