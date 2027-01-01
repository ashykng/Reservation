namespace backend.Application.ReferenceData;

public sealed record CatStatusDto(Guid Id, string Code, string Name, bool IsActive);

public sealed record BaseInfoDto(
    Guid Id,
    Guid CatStatusId,
    string CatStatusCode,
    string Code,
    string Name,
    int SortOrder,
    bool IsActive);

public sealed record ProvinceDto(Guid Id, string Code, string Name, bool IsActive);

public sealed record CityDto(
    Guid Id,
    Guid ProvinceId,
    string ProvinceName,
    string Code,
    string Name,
    bool IsActive);