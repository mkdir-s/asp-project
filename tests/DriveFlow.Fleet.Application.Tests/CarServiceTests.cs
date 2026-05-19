using DriveFlow.Fleet.Application.Abstractions;
using DriveFlow.Fleet.Application.Models;
using DriveFlow.Fleet.Application.Services;
using DriveFlow.Fleet.Domain;
using Moq;

namespace DriveFlow.Fleet.Application.Tests;

public sealed class CarServiceTests
{
    [Fact]
    public async Task ReserveForBookingAsync_ReturnsFailure_WhenReservationDatesOverlap()
    {
        var car = CreateCar("Toyota", "Corolla", CarCategory.Economy, 45m);
        var existingReservation = CarReservation.Create(
            Guid.NewGuid(),
            car.Id,
            new DateOnly(2026, 6, 1),
            new DateOnly(2026, 6, 5));

        var service = CreateService(new[] { car }, new[] { existingReservation });

        var result = await service.ReserveForBookingAsync(
            Guid.NewGuid(),
            car.Id,
            new DateOnly(2026, 6, 3),
            new DateOnly(2026, 6, 7),
            CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Contains("already reserved", result.FailureReason);
    }

    [Fact]
    public async Task ReserveForBookingAsync_AddsReservation_WhenCarIsAvailable()
    {
        var car = CreateCar("Nissan", "Leaf", CarCategory.Compact, 62m);
        var reservations = new List<CarReservation>();
        var unitOfWork = new Mock<IFleetUnitOfWork>();
        unitOfWork.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        var service = CreateService(new[] { car }, reservations, unitOfWork);

        var result = await service.ReserveForBookingAsync(
            Guid.NewGuid(),
            car.Id,
            new DateOnly(2026, 6, 10),
            new DateOnly(2026, 6, 12),
            CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Single(reservations);
        unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task SearchAsync_FiltersByCategoryRateAndAvailability()
    {
        var economy = CreateCar("Toyota", "Corolla", CarCategory.Economy, 45m);
        var premium = CreateCar("Mercedes-Benz", "E-Class", CarCategory.Premium, 135m);
        var reservations = new[]
        {
            CarReservation.Create(
                Guid.NewGuid(),
                premium.Id,
                new DateOnly(2026, 6, 10),
                new DateOnly(2026, 6, 12))
        };
        var service = CreateService(new[] { economy, premium }, reservations);

        var result = await service.SearchAsync(
            new CarSearchQuery
            {
                MaxDailyRate = 100m,
                AvailableFrom = new DateOnly(2026, 6, 10),
                AvailableTo = new DateOnly(2026, 6, 12)
            },
            CancellationToken.None);

        Assert.Single(result.Items);
        Assert.Equal(economy.Id, result.Items.Single().Id);
    }

    private static CarService CreateService(
        IEnumerable<Car> cars,
        IEnumerable<CarReservation> reservations,
        Mock<IFleetUnitOfWork>? unitOfWork = null)
    {
        return CreateService(cars, reservations.ToList(), unitOfWork);
    }

    private static CarService CreateService(
        IEnumerable<Car> cars,
        List<CarReservation> reservations,
        Mock<IFleetUnitOfWork>? unitOfWork = null)
    {
        unitOfWork ??= new Mock<IFleetUnitOfWork>();
        unitOfWork.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        return new CarService(
            new InMemoryCarRepository(cars.ToList()),
            new InMemoryReservationRepository(reservations),
            new NullCarCache(),
            unitOfWork.Object);
    }

    private static Car CreateCar(string make, string model, CarCategory category, decimal dailyRate)
    {
        return Car.Create(make, model, 2023, category, dailyRate, "Almaty", 5, TransmissionType.Automatic, FuelType.Petrol, 1_000);
    }

    private sealed class InMemoryCarRepository : ICarRepository
    {
        private readonly List<Car> _cars;

        public InMemoryCarRepository(List<Car> cars)
        {
            _cars = cars;
        }

        public IQueryable<Car> Query() => _cars.AsQueryable();

        public Task<Car?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
        {
            return Task.FromResult(_cars.FirstOrDefault(car => car.Id == id));
        }

        public Task AddAsync(Car car, CancellationToken cancellationToken)
        {
            _cars.Add(car);
            return Task.CompletedTask;
        }

        public void Remove(Car car)
        {
            _cars.Remove(car);
        }
    }

    private sealed class InMemoryReservationRepository : ICarReservationRepository
    {
        private readonly List<CarReservation> _reservations;

        public InMemoryReservationRepository(List<CarReservation> reservations)
        {
            _reservations = reservations;
        }

        public IQueryable<CarReservation> Query() => _reservations.AsQueryable();

        public Task<CarReservation?> GetByBookingIdAsync(Guid bookingId, CancellationToken cancellationToken)
        {
            return Task.FromResult(_reservations.FirstOrDefault(reservation => reservation.BookingId == bookingId));
        }

        public Task AddAsync(CarReservation reservation, CancellationToken cancellationToken)
        {
            _reservations.Add(reservation);
            return Task.CompletedTask;
        }
    }

    private sealed class NullCarCache : ICarCache
    {
        public Task<CarDto?> GetCarAsync(Guid carId, CancellationToken cancellationToken) => Task.FromResult<CarDto?>(null);

        public Task SetCarAsync(CarDto car, CancellationToken cancellationToken) => Task.CompletedTask;

        public Task RemoveCarAsync(Guid carId, CancellationToken cancellationToken) => Task.CompletedTask;

        public Task<PagedResult<CarDto>?> GetSearchAsync(string key, CancellationToken cancellationToken)
        {
            return Task.FromResult<PagedResult<CarDto>?>(null);
        }

        public Task SetSearchAsync(string key, PagedResult<CarDto> result, CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }

        public Task ClearSearchAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
