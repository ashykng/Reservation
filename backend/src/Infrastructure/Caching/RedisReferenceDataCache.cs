using System.Text.Json;
using backend.Application.Common.Interfaces;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;

namespace backend.Infrastructure.Caching;

public sealed class RedisReferenceDataCache(
    IDistributedCache distributedCache,
    ILogger<RedisReferenceDataCache> logger) : IReferenceDataCache
{
    private const string KeyPrefix = "reference-data";
    private static readonly DistributedCacheEntryOptions CacheEntryOptions = new()
    {
        AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5)
    };

    public async Task<T?> GetOrCreateAsync<T>(
        ReferenceDataCacheGroup group,
        string key,
        Func<CancellationToken, Task<T?>> factory,
        CancellationToken cancellationToken)
        where T : class
    {
        var version = "0";
        var cacheKey = string.Empty;
        try
        {
            version = await distributedCache.GetStringAsync(GetVersionKey(group), cancellationToken) ?? version;
            cacheKey = GetCacheKey(group, version, key);
            var cachedValue = await distributedCache.GetAsync(cacheKey, cancellationToken);
            if (cachedValue is not null && JsonSerializer.Deserialize<T>(cachedValue) is { } cached)
            {
                return cached;
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogWarning(exception, "Unable to read reference data from Redis for cache group {CacheGroup}.", group);
            return await factory(cancellationToken);
        }

        var value = await factory(cancellationToken);
        if (value is null)
        {
            return null;
        }

        try
        {
            cacheKey = GetCacheKey(group, version, key);
            await distributedCache.SetAsync(
                cacheKey,
                JsonSerializer.SerializeToUtf8Bytes(value),
                CacheEntryOptions,
                cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogWarning(exception, "Unable to write reference data to Redis for cache group {CacheGroup}.", group);
        }

        return value;
    }

    public async Task InvalidateAsync(
        CancellationToken cancellationToken,
        params ReferenceDataCacheGroup[] groups)
    {
        foreach (var group in groups.Distinct())
        {
            try
            {
                await distributedCache.SetStringAsync(
                    GetVersionKey(group),
                    Guid.NewGuid().ToString("N"),
                    new DistributedCacheEntryOptions(),
                    cancellationToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                logger.LogWarning(exception, "Unable to invalidate reference data in Redis for cache group {CacheGroup}.", group);
            }
        }
    }

    public Task InvalidateAllAsync(CancellationToken cancellationToken) =>
        InvalidateAsync(cancellationToken, Enum.GetValues<ReferenceDataCacheGroup>());

    private static string GetVersionKey(ReferenceDataCacheGroup group) =>
        $"{KeyPrefix}:version:{group.ToString().ToLowerInvariant()}";

    private static string GetCacheKey(ReferenceDataCacheGroup group, string version, string key) =>
        $"{KeyPrefix}:{group.ToString().ToLowerInvariant()}:{version}:{key}";
}