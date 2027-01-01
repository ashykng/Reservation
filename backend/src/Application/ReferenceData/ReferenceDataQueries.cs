using backend.Application.Common.Interfaces;

namespace backend.Application.ReferenceData;

public sealed record GetCatStatusesQuery : IRequest<IReadOnlyList<CatStatusDto>>;

public sealed class GetCatStatusesQueryHandler(IApplicationDbContext context, IReferenceDataCache cache)
    : IRequestHandler<GetCatStatusesQuery, IReadOnlyList<CatStatusDto>>
{
    public async Task<IReadOnlyList<CatStatusDto>> Handle(
        GetCatStatusesQuery request,
        CancellationToken cancellationToken) =>
        await cache.GetOrCreateAsync<List<CatStatusDto>>(
            ReferenceDataCacheGroup.CatStatuses,
            "all",
            async token => await context.catstatuses
                .AsNoTracking()
                .OrderBy(item => item.name)
                .Select(item => new CatStatusDto(item.id, item.code, item.name, item.is_active))
                .ToListAsync(token),
            cancellationToken) ?? [];
}

public sealed record GetCatStatusQuery(Guid Id) : IRequest<CatStatusDto?>;

public sealed class GetCatStatusQueryHandler(IApplicationDbContext context, IReferenceDataCache cache)
    : IRequestHandler<GetCatStatusQuery, CatStatusDto?>
{
    public Task<CatStatusDto?> Handle(GetCatStatusQuery request, CancellationToken cancellationToken) =>
        cache.GetOrCreateAsync(
            ReferenceDataCacheGroup.CatStatuses,
            $"by-id:{request.Id:N}",
            async token => await context.catstatuses
                .AsNoTracking()
                .Where(item => item.id == request.Id)
                .Select(item => new CatStatusDto(item.id, item.code, item.name, item.is_active))
                .SingleOrDefaultAsync(token),
            cancellationToken);
}

public sealed record GetBaseInfosQuery(Guid? CatStatusId = null) : IRequest<IReadOnlyList<BaseInfoDto>>;

public sealed class GetBaseInfosQueryHandler(IApplicationDbContext context, IReferenceDataCache cache)
    : IRequestHandler<GetBaseInfosQuery, IReadOnlyList<BaseInfoDto>>
{
    public async Task<IReadOnlyList<BaseInfoDto>> Handle(
        GetBaseInfosQuery request,
        CancellationToken cancellationToken)
    {
        var key = request.CatStatusId.HasValue ? $"by-category:{request.CatStatusId.Value:N}" : "all";
        return await cache.GetOrCreateAsync<List<BaseInfoDto>>(
            ReferenceDataCacheGroup.BaseInfos,
            key,
            async token =>
            {
                var baseInfos = context.baseinfos.AsNoTracking();
                if (request.CatStatusId.HasValue)
                {
                    baseInfos = baseInfos.Where(item => item.cat_status_id == request.CatStatusId.Value);
                }

                return await baseInfos
                    .OrderBy(item => item.sort_order)
                    .ThenBy(item => item.name)
                    .Select(item => new BaseInfoDto(
                        item.id,
                        item.cat_status_id,
                        item.cat_status.code,
                        item.code,
                        item.name,
                        item.sort_order,
                        item.is_active))
                    .ToListAsync(token);
            },
            cancellationToken) ?? [];
    }
}

public sealed record GetBaseInfoQuery(Guid Id) : IRequest<BaseInfoDto?>;

public sealed class GetBaseInfoQueryHandler(IApplicationDbContext context, IReferenceDataCache cache)
    : IRequestHandler<GetBaseInfoQuery, BaseInfoDto?>
{
    public Task<BaseInfoDto?> Handle(GetBaseInfoQuery request, CancellationToken cancellationToken) =>
        cache.GetOrCreateAsync(
            ReferenceDataCacheGroup.BaseInfos,
            $"by-id:{request.Id:N}",
            async token => await context.baseinfos
                .AsNoTracking()
                .Where(item => item.id == request.Id)
                .Select(item => new BaseInfoDto(
                    item.id,
                    item.cat_status_id,
                    item.cat_status.code,
                    item.code,
                    item.name,
                    item.sort_order,
                    item.is_active))
                .SingleOrDefaultAsync(token),
            cancellationToken);
}

public sealed record GetProvincesQuery : IRequest<IReadOnlyList<ProvinceDto>>;

public sealed class GetProvincesQueryHandler(IApplicationDbContext context, IReferenceDataCache cache)
    : IRequestHandler<GetProvincesQuery, IReadOnlyList<ProvinceDto>>
{
    public async Task<IReadOnlyList<ProvinceDto>> Handle(
        GetProvincesQuery request,
        CancellationToken cancellationToken) =>
        await cache.GetOrCreateAsync<List<ProvinceDto>>(
            ReferenceDataCacheGroup.Provinces,
            "all",
            async token => await context.provinces
                .AsNoTracking()
                .OrderBy(item => item.name)
                .Select(item => new ProvinceDto(item.id, item.code, item.name, item.is_active))
                .ToListAsync(token),
            cancellationToken) ?? [];
}

public sealed record GetProvinceQuery(Guid Id) : IRequest<ProvinceDto?>;

public sealed class GetProvinceQueryHandler(IApplicationDbContext context, IReferenceDataCache cache)
    : IRequestHandler<GetProvinceQuery, ProvinceDto?>
{
    public Task<ProvinceDto?> Handle(GetProvinceQuery request, CancellationToken cancellationToken) =>
        cache.GetOrCreateAsync(
            ReferenceDataCacheGroup.Provinces,
            $"by-id:{request.Id:N}",
            async token => await context.provinces
                .AsNoTracking()
                .Where(item => item.id == request.Id)
                .Select(item => new ProvinceDto(item.id, item.code, item.name, item.is_active))
                .SingleOrDefaultAsync(token),
            cancellationToken);
}

public sealed record GetCitiesQuery(Guid? ProvinceId = null) : IRequest<IReadOnlyList<CityDto>>;

public sealed class GetCitiesQueryHandler(IApplicationDbContext context, IReferenceDataCache cache)
    : IRequestHandler<GetCitiesQuery, IReadOnlyList<CityDto>>
{
    public async Task<IReadOnlyList<CityDto>> Handle(
        GetCitiesQuery request,
        CancellationToken cancellationToken)
    {
        var key = request.ProvinceId.HasValue ? $"by-province:{request.ProvinceId.Value:N}" : "all";
        return await cache.GetOrCreateAsync<List<CityDto>>(
            ReferenceDataCacheGroup.Cities,
            key,
            async token =>
            {
                var cities = context.cities.AsNoTracking();
                if (request.ProvinceId.HasValue)
                {
                    cities = cities.Where(item => item.province_id == request.ProvinceId.Value);
                }

                return await cities
                    .OrderBy(item => item.name)
                    .Select(item => new CityDto(
                        item.id,
                        item.province_id,
                        item.province.name,
                        item.code,
                        item.name,
                        item.is_active))
                    .ToListAsync(token);
            },
            cancellationToken) ?? [];
    }
}

public sealed record GetCityQuery(Guid Id) : IRequest<CityDto?>;

public sealed class GetCityQueryHandler(IApplicationDbContext context, IReferenceDataCache cache)
    : IRequestHandler<GetCityQuery, CityDto?>
{
    public Task<CityDto?> Handle(GetCityQuery request, CancellationToken cancellationToken) =>
        cache.GetOrCreateAsync(
            ReferenceDataCacheGroup.Cities,
            $"by-id:{request.Id:N}",
            async token => await context.cities
                .AsNoTracking()
                .Where(item => item.id == request.Id)
                .Select(item => new CityDto(
                    item.id,
                    item.province_id,
                    item.province.name,
                    item.code,
                    item.name,
                    item.is_active))
                .SingleOrDefaultAsync(token),
            cancellationToken);
}