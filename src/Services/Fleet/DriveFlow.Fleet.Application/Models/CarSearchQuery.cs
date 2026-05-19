using DriveFlow.Fleet.Domain;

namespace DriveFlow.Fleet.Application.Models;

public sealed record CarSearchQuery
{
    public string? SearchTerm { get; init; }
    public CarCategory? Category { get; init; }
    public string? Location { get; init; }
    public decimal? MinDailyRate { get; init; }
    public decimal? MaxDailyRate { get; init; }
    public int? MinSeats { get; init; }
    public TransmissionType? Transmission { get; init; }
    public FuelType? FuelType { get; init; }
    public CarStatus? Status { get; init; }
    public DateOnly? AvailableFrom { get; init; }
    public DateOnly? AvailableTo { get; init; }
    public string? SortBy { get; init; }
    public bool Descending { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;

    public string ToCacheKey()
    {
        return string.Join(
            ':',
            SearchTerm,
            Category,
            Location,
            MinDailyRate,
            MaxDailyRate,
            MinSeats,
            Transmission,
            FuelType,
            Status,
            AvailableFrom,
            AvailableTo,
            SortBy,
            Descending,
            Page,
            PageSize);
    }
}
