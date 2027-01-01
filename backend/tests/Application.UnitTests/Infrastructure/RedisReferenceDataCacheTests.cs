using backend.Application.Common.Interfaces;
using backend.Infrastructure.Caching;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using NUnit.Framework;
using Shouldly;

namespace backend.Application.UnitTests.Infrastructure;

public sealed class RedisReferenceDataCacheTests
{
    [Test]
    public async Task CachedValuesAreReusedUntilTheirGroupIsInvalidated()
    {
        var values = new Dictionary<string, byte[]>();
        var distributedCache = new Mock<IDistributedCache>();
        distributedCache
            .Setup(cache => cache.GetAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns((string key, CancellationToken _) =>
                Task.FromResult(values.TryGetValue(key, out var value) ? value : null));
        distributedCache
            .Setup(cache => cache.SetAsync(
                It.IsAny<string>(),
                It.IsAny<byte[]>(),
                It.IsAny<DistributedCacheEntryOptions>(),
                It.IsAny<CancellationToken>()))
            .Returns((string key, byte[] value, DistributedCacheEntryOptions _, CancellationToken _) =>
            {
                values[key] = value;
                return Task.CompletedTask;
            });

        var cache = new RedisReferenceDataCache(
            distributedCache.Object,
            NullLogger<RedisReferenceDataCache>.Instance);
        var factoryCalls = 0;
        Task<string?> CreateValue(CancellationToken _) => Task.FromResult<string?>($"value-{++factoryCalls}");

        (await cache.GetOrCreateAsync<string>(ReferenceDataCacheGroup.CatStatuses, "all", CreateValue, default))
            .ShouldBe("value-1");
        (await cache.GetOrCreateAsync<string>(ReferenceDataCacheGroup.CatStatuses, "all", CreateValue, default))
            .ShouldBe("value-1");
        factoryCalls.ShouldBe(1);

        await cache.InvalidateAsync(default, ReferenceDataCacheGroup.CatStatuses);

        (await cache.GetOrCreateAsync<string>(ReferenceDataCacheGroup.CatStatuses, "all", CreateValue, default))
            .ShouldBe("value-2");
        factoryCalls.ShouldBe(2);
        (await cache.GetOrCreateAsync<string>(ReferenceDataCacheGroup.BaseInfos, "all", CreateValue, default))
            .ShouldBe("value-3");
    }
}