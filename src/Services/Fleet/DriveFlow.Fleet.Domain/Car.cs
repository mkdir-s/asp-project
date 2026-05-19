namespace DriveFlow.Fleet.Domain;

public sealed class Car
{
    private Car()
    {
    }

    private Car(
        Guid id,
        string make,
        string model,
        int year,
        CarCategory category,
        decimal dailyRate,
        string location,
        int seats,
        TransmissionType transmission,
        FuelType fuelType,
        int mileage)
    {
        Id = id;
        CreatedAtUtc = DateTime.UtcNow;
        Status = CarStatus.Available;
        UpdateDetails(make, model, year, category, dailyRate, location, seats, transmission, fuelType, mileage);
    }

    public Guid Id { get; private set; }
    public string Make { get; private set; } = string.Empty;
    public string Model { get; private set; } = string.Empty;
    public int Year { get; private set; }
    public CarCategory Category { get; private set; }
    public decimal DailyRate { get; private set; }
    public string Location { get; private set; } = string.Empty;
    public int Seats { get; private set; }
    public TransmissionType Transmission { get; private set; }
    public FuelType FuelType { get; private set; }
    public int Mileage { get; private set; }
    public CarStatus Status { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime? UpdatedAtUtc { get; private set; }
    public ICollection<CarReservation> Reservations { get; private set; } = new List<CarReservation>();

    public static Car Create(
        string make,
        string model,
        int year,
        CarCategory category,
        decimal dailyRate,
        string location,
        int seats,
        TransmissionType transmission,
        FuelType fuelType,
        int mileage)
    {
        return new Car(Guid.NewGuid(), make, model, year, category, dailyRate, location, seats, transmission, fuelType, mileage);
    }

    public void UpdateDetails(
        string make,
        string model,
        int year,
        CarCategory category,
        decimal dailyRate,
        string location,
        int seats,
        TransmissionType transmission,
        FuelType fuelType,
        int mileage)
    {
        if (string.IsNullOrWhiteSpace(make))
        {
            throw new ArgumentException("Car make is required.", nameof(make));
        }

        if (string.IsNullOrWhiteSpace(model))
        {
            throw new ArgumentException("Car model is required.", nameof(model));
        }

        if (year < 1990 || year > DateTime.UtcNow.Year + 1)
        {
            throw new ArgumentOutOfRangeException(nameof(year), "Car year is outside the supported range.");
        }

        if (dailyRate <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(dailyRate), "Daily rate must be positive.");
        }

        if (string.IsNullOrWhiteSpace(location))
        {
            throw new ArgumentException("Location is required.", nameof(location));
        }

        if (seats is < 2 or > 9)
        {
            throw new ArgumentOutOfRangeException(nameof(seats), "Seats must be between 2 and 9.");
        }

        if (mileage < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(mileage), "Mileage cannot be negative.");
        }

        Make = make.Trim();
        Model = model.Trim();
        Year = year;
        Category = category;
        DailyRate = dailyRate;
        Location = location.Trim();
        Seats = seats;
        Transmission = transmission;
        FuelType = fuelType;
        Mileage = mileage;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void PutIntoMaintenance()
    {
        Status = CarStatus.Maintenance;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void MarkAvailable()
    {
        Status = CarStatus.Available;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void Retire()
    {
        Status = CarStatus.Retired;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void EnsureReservable()
    {
        if (Status != CarStatus.Available)
        {
            throw new InvalidOperationException($"Car is not available for reservation. Current status: {Status}.");
        }
    }
}
