namespace DriveFlow.Booking.Domain;

public sealed class Booking
{
    private Booking()
    {
    }

    private Booking(
        Guid userId,
        Guid carId,
        DateOnly pickupDate,
        DateOnly returnDate,
        decimal dailyRate,
        DateTime createdAtUtc)
    {
        Id = Guid.NewGuid();
        UserId = userId;
        CarId = carId;
        PickupDate = pickupDate;
        ReturnDate = returnDate;
        DailyRate = dailyRate;
        TotalPrice = CalculateTotalPrice(pickupDate, returnDate, dailyRate);
        Status = BookingStatus.Pending;
        CreatedAtUtc = createdAtUtc;
    }

    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public Guid CarId { get; private set; }
    public DateOnly PickupDate { get; private set; }
    public DateOnly ReturnDate { get; private set; }
    public decimal DailyRate { get; private set; }
    public decimal TotalPrice { get; private set; }
    public BookingStatus Status { get; private set; }
    public string? FailureReason { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime? ConfirmedAtUtc { get; private set; }
    public DateTime? CancelledAtUtc { get; private set; }

    public static Booking Create(
        Guid userId,
        Guid carId,
        DateOnly pickupDate,
        DateOnly returnDate,
        decimal dailyRate,
        DateTime createdAtUtc)
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException("User id is required.", nameof(userId));
        }

        if (carId == Guid.Empty)
        {
            throw new ArgumentException("Car id is required.", nameof(carId));
        }

        if (pickupDate >= returnDate)
        {
            throw new ArgumentException("Return date must be after pickup date.", nameof(returnDate));
        }

        var today = DateOnly.FromDateTime(createdAtUtc);
        if (pickupDate < today)
        {
            throw new ArgumentException("Pickup date cannot be in the past.", nameof(pickupDate));
        }

        var rentalDays = returnDate.DayNumber - pickupDate.DayNumber;
        if (rentalDays > 30)
        {
            throw new ArgumentException("Rental duration cannot exceed 30 days.", nameof(returnDate));
        }

        if (dailyRate <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(dailyRate), "Daily rate must be positive.");
        }

        return new Booking(userId, carId, pickupDate, returnDate, dailyRate, createdAtUtc);
    }

    public bool Overlaps(DateOnly pickupDate, DateOnly returnDate)
    {
        return Status is BookingStatus.Pending or BookingStatus.Confirmed &&
               PickupDate < returnDate &&
               pickupDate < ReturnDate;
    }

    public void Confirm(DateTime confirmedAtUtc)
    {
        if (Status == BookingStatus.Confirmed)
        {
            return;
        }

        if (Status != BookingStatus.Pending)
        {
            throw new InvalidOperationException($"Only pending bookings can be confirmed. Current status: {Status}.");
        }

        Status = BookingStatus.Confirmed;
        ConfirmedAtUtc = confirmedAtUtc;
        FailureReason = null;
    }

    public void Reject(string reason)
    {
        if (Status == BookingStatus.Rejected)
        {
            return;
        }

        if (Status != BookingStatus.Pending)
        {
            throw new InvalidOperationException($"Only pending bookings can be rejected. Current status: {Status}.");
        }

        Status = BookingStatus.Rejected;
        FailureReason = string.IsNullOrWhiteSpace(reason) ? "Reservation rejected." : reason.Trim();
    }

    public void Cancel(DateTime cancelledAtUtc)
    {
        if (Status == BookingStatus.Cancelled)
        {
            return;
        }

        if (Status == BookingStatus.Rejected)
        {
            throw new InvalidOperationException("Rejected bookings cannot be cancelled.");
        }

        Status = BookingStatus.Cancelled;
        CancelledAtUtc = cancelledAtUtc;
    }

    public bool BelongsTo(Guid userId)
    {
        return UserId == userId;
    }

    private static decimal CalculateTotalPrice(DateOnly pickupDate, DateOnly returnDate, decimal dailyRate)
    {
        var days = returnDate.DayNumber - pickupDate.DayNumber;
        var subtotal = days * dailyRate;
        var weeklyDiscount = days >= 7 ? subtotal * 0.1m : 0m;
        return decimal.Round(subtotal - weeklyDiscount, 2);
    }
}
