namespace DriveFlow.Booking.Application.Models;

public sealed record CarQuote(Guid CarId, decimal DailyRate, string Status);
