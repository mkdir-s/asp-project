using DriveFlow.Booking.Domain;

namespace DriveFlow.Booking.Application.Models;

public sealed record BookingDto(
    Guid Id,
    Guid UserId,
    Guid CarId,
    DateOnly PickupDate,
    DateOnly ReturnDate,
    decimal DailyRate,
    decimal TotalPrice,
    BookingStatus Status,
    string? FailureReason,
    DateTime CreatedAtUtc,
    DateTime? ConfirmedAtUtc,
    DateTime? CancelledAtUtc);
