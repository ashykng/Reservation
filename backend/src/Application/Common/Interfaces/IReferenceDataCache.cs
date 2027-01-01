namespace backend.Application.Common.Interfaces;

public enum ReferenceDataCacheGroup
{
    CatStatuses,
    BaseInfos,
    Provinces,
    Cities
}

public interface IReferenceDataCache
{
    Task<T?> GetOrCreateAsync<T>(
        ReferenceDataCacheGroup group,
        string key,
        Func<CancellationToken, Task<T?>> factory,
        CancellationToken cancellationToken)
        where T : class;

    Task InvalidateAsync(CancellationToken cancellationToken, params ReferenceDataCacheGroup[] groups);

    Task InvalidateAllAsync(CancellationToken cancellationToken);
}