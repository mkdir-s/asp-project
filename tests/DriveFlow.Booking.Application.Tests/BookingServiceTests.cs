using DriveFlow.Booking.Application.Abstractions;
using DriveFlow.Booking.Application.Models;
using DriveFlow.Booking.Application.Services;
using DriveFlow.Booking.Domain;
using Moq;
using BookingEntity = DriveFlow.Booking.Domain.Booking;

namespace DriveFlow.Booking.Application.Tests;

public sealed class BookingServiceTests
{
    private static readonly DateTime FixedNow = new(2026, 6, 1, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task CreateAsync_CalculatesPriceAndPublishesBookingCreatedEvent()
    {
        var carId = Guid.NewGuid();
        var repository = new InMemoryBookingRepository();
        var publisher = new Mock<IBookingEventPublisher>();
        var service = CreateService(repository, publisher: publisher, carId: carId, dailyRate: 100m);

        var result = await service.CreateAsync(
            new CreateBookingCommand(Guid.NewGuid(), carId, new DateOnly(2026, 6, 10), new DateOnly(2026, 6, 13)),
            CancellationToken.None);

        Assert.Equal(BookingStatus.Pending, result.Status);
        Assert.Equal(300m, result.TotalPrice);
        Assert.Single(repository.Items);
        publisher.Verify(x => x.PublishBookingCreatedAsync(It.IsAny<BookingEntity>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_RejectsOverlappingActiveBooking()
    {
        var carId = Guid.NewGuid();
        var existing = BookingEntity.Create(
            Guid.NewGuid(),
            carId,
            new DateOnly(2026, 6, 10),
            new DateOnly(2026, 6, 13),
            90m,
            FixedNow);

        var repository = new InMemoryBookingRepository(existing);
        var publisher = new Mock<IBookingEventPublisher>();
        var service = CreateService(repository, publisher: publisher, carId: carId, dailyRate: 90m);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.CreateAsync(
                new CreateBookingCommand(Guid.NewGuid(), carId, new DateOnly(2026, 6, 12), new DateOnly(2026, 6, 15)),
                CancellationToken.None));

        publisher.Verify(x => x.PublishBookingCreatedAsync(It.IsAny<BookingEntity>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task RejectReservationAsync_MarksPendingBookingAsRejected()
    {
        var booking = BookingEntity.Create(
            Guid.NewGuid(),
            Guid.NewGuid(),
            new DateOnly(2026, 6, 10),
            new DateOnly(2026, 6, 12),
            80m,
            FixedNow);

        var repository = new InMemoryBookingRepository(booking);
        var service = CreateService(repository);

        await service.RejectReservationAsync(booking.Id, "Car is already reserved.", CancellationToken.None);

        Assert.Equal(BookingStatus.Rejected, booking.Status);
        Assert.Equal("Car is already reserved.", booking.FailureReason);
    }

    private static BookingService CreateService(
        InMemoryBookingRepository repository,
        Mock<IBookingEventPublisher>? publisher = null,
        Guid? carId = null,
        decimal dailyRate = 75m)
    {
        publisher ??= new Mock<IBookingEventPublisher>();
        var unitOfWork = new Mock<IBookingUnitOfWork>();
        unitOfWork.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        var client = new Mock<ICarCatalogClient>();
        client.Setup(x => x.GetCarQuoteAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid requestedCarId, CancellationToken _) =>
                new CarQuote(requestedCarId, dailyRate, "Available"));

        return new BookingService(
            repository,
            unitOfWork.Object,
            publisher.Object,
            client.Object,
            new FixedClock(FixedNow));
    }

    private sealed class InMemoryBookingRepository : IBookingRepository
    {
        public InMemoryBookingRepository(params BookingEntity[] bookings)
        {
            Items = bookings.ToList();
        }

        public List<BookingEntity> Items { get; }

        public IQueryable<BookingEntity> Query() => Items.AsQueryable();

        public Task<BookingEntity?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
        {
            return Task.FromResult(Items.FirstOrDefault(booking => booking.Id == id));
        }

        public Task AddAsync(BookingEntity booking, CancellationToken cancellationToken)
        {
            Items.Add(booking);
            return Task.CompletedTask;
        }
    }

    private sealed class FixedClock : IClock
    {
        public FixedClock(DateTime utcNow)
        {
            UtcNow = utcNow;
        }

        public DateTime UtcNow { get; }
    }
}
