using System.Text.Json;
using DriveFlow.Booking.Application.Abstractions;
using DriveFlow.Booking.Application.Models;

namespace DriveFlow.Booking.Infrastructure.External;

public sealed class FleetCatalogClient : ICarCatalogClient
{
    private readonly HttpClient _httpClient;

    public FleetCatalogClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<CarQuote?> GetCarQuoteAsync(Guid carId, CancellationToken cancellationToken)
    {
        using var response = await _httpClient.GetAsync($"/api/cars/{carId}", cancellationToken);
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
        var root = document.RootElement;
        return new CarQuote(
            root.GetProperty("id").GetGuid(),
            root.GetProperty("dailyRate").GetDecimal(),
            root.GetProperty("status").GetString() ?? "Unknown");
    }
}
