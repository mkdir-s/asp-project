using DriveFlow.Fleet.Application.Abstractions;
using DriveFlow.Fleet.Application.Models;
using DriveFlow.Fleet.Domain;

namespace DriveFlow.Fleet.Application.Services;

public sealed class CarService : ICarService
{
    private readonly ICarRepository _cars;
    private readonly ICarReservationRepository _reservations;
    private readonly ICarCache _cache;
    private readonly IFleetUnitOfWork _unitOfWork;

    public CarService(
        ICarRepository cars,
        ICarReservationRepository reservations,
        ICarCache cache,
        IFleetUnitOfWork unitOfWork)
    {
        _cars = cars;
        _reservations = reservations;
        _cache = cache;
        _unitOfWork = unitOfWork;
    }

    public async Task<CarDto> CreateAsync(CreateCarRequest request, CancellationToken cancellationToken)
    {
        var car = Car.Create(
            request.Make,
            request.Model,
            request.Year,
            request.Category,
            request.DailyRate,
            request.Location,
            request.Seats,
            request.Transmission,
            request.FuelType,
            request.Mileage);

        await _cars.AddAsync(car, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _cache.ClearSearchAsync(cancellationToken);

        return ToDto(car);
    }

    public async Task<CarDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var cached = await _cache.GetCarAsync(id, cancellationToken);
        if (cached is not null)
        {
            return cached;
        }

        var car = await _cars.GetByIdAsync(id, cancellationToken);
        if (car is null)
        {
            return null;
        }

        var dto = ToDto(car);
        await _cache.SetCarAsync(dto, cancellationToken);
        return dto;
    }

    public async Task<PagedResult<CarDto>> SearchAsync(CarSearchQuery query, CancellationToken cancellationToken)
    {
        var page = Math.Max(query.Page, 1);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);
        var normalizedQuery = query with { Page = page, PageSize = pageSize };
        var cacheKey = $"cars:search:{normalizedQuery.ToCacheKey()}";

        var cached = await _cache.GetSearchAsync(cacheKey, cancellationToken);
        if (cached is not null)
        {
            return cached;
        }

        var cars = _cars.Query();

        if (!string.IsNullOrWhiteSpace(query.SearchTerm))
        {
            var term = query.SearchTerm.Trim().ToLowerInvariant();
            cars = cars.Where(car =>
                car.Make.ToLower().Contains(term) ||
                car.Model.ToLower().Contains(term));
        }

        if (query.Category.HasValue)
        {
            cars = cars.Where(car => car.Category == query.Category.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Location))
        {
            var location = query.Location.Trim().ToLowerInvariant();
            cars = cars.Where(car => car.Location.ToLower().Contains(location));
        }

        if (query.MinDailyRate.HasValue)
        {
            cars = cars.Where(car => car.DailyRate >= query.MinDailyRate.Value);
        }

        if (query.MaxDailyRate.HasValue)
        {
            cars = cars.Where(car => car.DailyRate <= query.MaxDailyRate.Value);
        }

        if (query.MinSeats.HasValue)
        {
            cars = cars.Where(car => car.Seats >= query.MinSeats.Value);
        }

        if (query.Transmission.HasValue)
        {
            cars = cars.Where(car => car.Transmission == query.Transmission.Value);
        }

        if (query.FuelType.HasValue)
        {
            cars = cars.Where(car => car.FuelType == query.FuelType.Value);
        }

        if (query.Status.HasValue)
        {
            cars = cars.Where(car => car.Status == query.Status.Value);
        }

        if (query.AvailableFrom.HasValue || query.AvailableTo.HasValue)
        {
            var availableFrom = query.AvailableFrom ?? DateOnly.FromDateTime(DateTime.UtcNow);
            var availableTo = query.AvailableTo ?? availableFrom.AddDays(1);
            if (availableFrom >= availableTo)
            {
                throw new ArgumentException("AvailableTo must be after AvailableFrom.");
            }

            var reservations = _reservations.Query();
            cars = cars.Where(car =>
                car.Status == CarStatus.Available &&
                !reservations.Any(reservation =>
                    reservation.CarId == car.Id &&
                    reservation.Status == ReservationStatus.Active &&
                    reservation.PickupDate < availableTo &&
                    availableFrom < reservation.ReturnDate));
        }

        cars = Sort(cars, query.SortBy, query.Descending);

        var totalCount = cars.Count();
        var items = cars
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .AsEnumerable()
            .Select(ToDto)
            .ToArray();

        var result = new PagedResult<CarDto>(items, page, pageSize, totalCount);
        await _cache.SetSearchAsync(cacheKey, result, cancellationToken);
        return result;
    }

    public async Task<CarDto?> UpdateAsync(Guid id, UpdateCarRequest request, CancellationToken cancellationToken)
    {
        var car = await _cars.GetByIdAsync(id, cancellationToken);
        if (car is null)
        {
            return null;
        }

        car.UpdateDetails(
            request.Make,
            request.Model,
            request.Year,
            request.Category,
            request.DailyRate,
            request.Location,
            request.Seats,
            request.Transmission,
            request.FuelType,
            request.Mileage);

        switch (request.Status)
        {
            case CarStatus.Available:
                car.MarkAvailable();
                break;
            case CarStatus.Maintenance:
                car.PutIntoMaintenance();
                break;
            case CarStatus.Retired:
                car.Retire();
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(request.Status), "Unsupported car status.");
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        var dto = ToDto(car);
        await _cache.SetCarAsync(dto, cancellationToken);
        await _cache.ClearSearchAsync(cancellationToken);
        return dto;
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var car = await _cars.GetByIdAsync(id, cancellationToken);
        if (car is null)
        {
            return false;
        }

        var hasActiveReservations = _reservations.Query()
            .Any(reservation => reservation.CarId == id && reservation.Status == ReservationStatus.Active);
        if (hasActiveReservations)
        {
            throw new InvalidOperationException("Cannot delete a car with active reservations.");
        }

        _cars.Remove(car);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _cache.RemoveCarAsync(id, cancellationToken);
        await _cache.ClearSearchAsync(cancellationToken);
        return true;
    }

    public async Task<ReserveCarResult> ReserveForBookingAsync(
        Guid bookingId,
        Guid carId,
        DateOnly pickupDate,
        DateOnly returnDate,
        CancellationToken cancellationToken)
    {
        var existingReservation = await _reservations.GetByBookingIdAsync(bookingId, cancellationToken);
        if (existingReservation is not null && existingReservation.Status == ReservationStatus.Active)
        {
            return ReserveCarResult.Success();
        }

        var car = await _cars.GetByIdAsync(carId, cancellationToken);
        if (car is null)
        {
            return ReserveCarResult.Failure("Car was not found.");
        }

        try
        {
            car.EnsureReservable();
        }
        catch (InvalidOperationException exception)
        {
            return ReserveCarResult.Failure(exception.Message);
        }

        var hasOverlap = _reservations.Query()
            .Any(reservation =>
                reservation.CarId == carId &&
                reservation.Status == ReservationStatus.Active &&
                reservation.PickupDate < returnDate &&
                pickupDate < reservation.ReturnDate);

        if (hasOverlap)
        {
            return ReserveCarResult.Failure("Car is already reserved for the selected dates.");
        }

        var reservationToAdd = CarReservation.Create(bookingId, carId, pickupDate, returnDate);
        await _reservations.AddAsync(reservationToAdd, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _cache.RemoveCarAsync(carId, cancellationToken);
        await _cache.ClearSearchAsync(cancellationToken);
        return ReserveCarResult.Success();
    }

    public async Task ReleaseForBookingAsync(Guid bookingId, CancellationToken cancellationToken)
    {
        var reservation = await _reservations.GetByBookingIdAsync(bookingId, cancellationToken);
        if (reservation is null)
        {
            return;
        }

        reservation.Release();
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _cache.RemoveCarAsync(reservation.CarId, cancellationToken);
        await _cache.ClearSearchAsync(cancellationToken);
    }

    private static IQueryable<Car> Sort(IQueryable<Car> cars, string? sortBy, bool descending)
    {
        return sortBy?.Trim().ToLowerInvariant() switch
        {
            "rate" or "dailyrate" => descending
                ? cars.OrderByDescending(car => car.DailyRate)
                : cars.OrderBy(car => car.DailyRate),
            "year" => descending
                ? cars.OrderByDescending(car => car.Year)
                : cars.OrderBy(car => car.Year),
            "seats" => descending
                ? cars.OrderByDescending(car => car.Seats)
                : cars.OrderBy(car => car.Seats),
            "make" => descending
                ? cars.OrderByDescending(car => car.Make).ThenByDescending(car => car.Model)
                : cars.OrderBy(car => car.Make).ThenBy(car => car.Model),
            _ => cars.OrderBy(car => car.Make).ThenBy(car => car.Model)
        };
    }

    private static CarDto ToDto(Car car)
    {
        return new CarDto(
            car.Id,
            car.Make,
            car.Model,
            car.Year,
            car.Category,
            car.DailyRate,
            car.Location,
            car.Seats,
            car.Transmission,
            car.FuelType,
            car.Mileage,
            car.Status);
    }
}
