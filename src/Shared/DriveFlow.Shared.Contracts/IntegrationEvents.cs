namespace DriveFlow.Shared.Contracts;

public sealed record BookingCreatedIntegrationEvent(
    Guid BookingId,
    Guid UserId,
    Guid CarId,
    DateOnly PickupDate,
    DateOnly ReturnDate,
    DateTime OccurredAtUtc);

public sealed record BookingCancelledIntegrationEvent(
    Guid BookingId,
    Guid UserId,
    Guid CarId,
    DateTime OccurredAtUtc);

public sealed record CarReservedIntegrationEvent(
    Guid BookingId,
    Guid CarId,
    DateTime OccurredAtUtc);

public sealed record CarReservationFailedIntegrationEvent(
    Guid BookingId,
    Guid CarId,
    string Reason,
    DateTime OccurredAtUtc);
