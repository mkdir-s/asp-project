namespace DriveFlow.Fleet.Domain;

public sealed class CarReservation
{
    private CarReservation()
    {
    }

    private CarReservation(Guid bookingId, Guid carId, DateOnly pickupDate, DateOnly returnDate)
    {
        Id = Guid.NewGuid();
        BookingId = bookingId;
        CarId = carId;
        PickupDate = pickupDate;
        ReturnDate = returnDate;
        Status = ReservationStatus.Active;
        CreatedAtUtc = DateTime.UtcNow;
    }

    public Guid Id { get; private set; }
    public Guid BookingId { get; private set; }
    public Guid CarId { get; private set; }
    public DateOnly PickupDate { get; private set; }
    public DateOnly ReturnDate { get; private set; }
    public ReservationStatus Status { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime? ReleasedAtUtc { get; private set; }
    public Car? Car { get; private set; }

    public static CarReservation Create(Guid bookingId, Guid carId, DateOnly pickupDate, DateOnly returnDate)
    {
        if (bookingId == Guid.Empty)
        {
            throw new ArgumentException("Booking id is required.", nameof(bookingId));
        }

        if (carId == Guid.Empty)
        {
            throw new ArgumentException("Car id is required.", nameof(carId));
        }

        if (pickupDate >= returnDate)
        {
            throw new ArgumentException("Return date must be after pickup date.", nameof(returnDate));
        }

        return new CarReservation(bookingId, carId, pickupDate, returnDate);
    }

    public bool Overlaps(DateOnly pickupDate, DateOnly returnDate)
    {
        return Status == ReservationStatus.Active &&
               PickupDate < returnDate &&
               pickupDate < ReturnDate;
    }

    public void Release()
    {
        if (Status == ReservationStatus.Released)
        {
            return;
        }

        Status = ReservationStatus.Released;
        ReleasedAtUtc = DateTime.UtcNow;
    }
}
