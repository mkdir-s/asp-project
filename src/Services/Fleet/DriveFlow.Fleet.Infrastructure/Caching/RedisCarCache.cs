using System.Text.Json;
using DriveFlow.Fleet.Application.Abstractions;
using DriveFlow.Fleet.Application.Models;
using Microsoft.Extensions.Caching.Distributed;

namespace DriveFlow.Fleet.Infrastructure.Caching;

public sealed class RedisCarCache : ICarCache
{
    private const string SearchVersionKey = "cars:search:version";
    private static readonly DistributedCacheEntryOptions CarOptions = new()
    {
        AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10)
    };

    private static readonly DistributedCacheEntryOptions SearchOptions = new()
    {
        AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(2)
    };

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly IDistributedCache _cache;

    public RedisCarCache(IDistributedCache cache)
    {
        _cache = cache;
    }

    public async Task<CarDto?> GetCarAsync(Guid carId, CancellationToken cancellationToken)
    {
        var json = await _cache.GetStringAsync(GetCarKey(carId), cancellationToken);
        return json is null ? null : JsonSerializer.Deserialize<CarDto>(json, JsonOptions);
    }

    public Task SetCarAsync(CarDto car, CancellationToken cancellationToken)
    {
        var json = JsonSerializer.Serialize(car, JsonOptions);
        return _cache.SetStringAsync(GetCarKey(car.Id), json, CarOptions, cancellationToken);
    }

    public Task RemoveCarAsync(Guid carId, CancellationToken cancellationToken)
    {
        return _cache.RemoveAsync(GetCarKey(carId), cancellationToken);
    }

    public async Task<PagedResult<CarDto>?> GetSearchAsync(string key, CancellationToken cancellationToken)
    {
        var versionedKey = await GetVersionedSearchKeyAsync(key, cancellationToken);
        var json = await _cache.GetStringAsync(versionedKey, cancellationToken);
        return json is null ? null : JsonSerializer.Deserialize<PagedResult<CarDto>>(json, JsonOptions);
    }

    public async Task SetSearchAsync(string key, PagedResult<CarDto> result, CancellationToken cancellationToken)
    {
        var versionedKey = await GetVersionedSearchKeyAsync(key, cancellationToken);
        var json = JsonSerializer.Serialize(result, JsonOptions);
        await _cache.SetStringAsync(versionedKey, json, SearchOptions, cancellationToken);
    }

    public Task ClearSearchAsync(CancellationToken cancellationToken)
    {
        return _cache.SetStringAsync(
            SearchVersionKey,
            Guid.NewGuid().ToString("N"),
            new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromDays(7) },
            cancellationToken);
    }

    private async Task<string> GetVersionedSearchKeyAsync(string key, CancellationToken cancellationToken)
    {
        var version = await _cache.GetStringAsync(SearchVersionKey, cancellationToken);
        if (string.IsNullOrWhiteSpace(version))
        {
            version = "initial";
            await _cache.SetStringAsync(
                SearchVersionKey,
                version,
                new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromDays(7) },
                cancellationToken);
        }

        return $"cars:search:{version}:{key}";
    }

    private static string GetCarKey(Guid carId) => $"cars:{carId:N}";
}
