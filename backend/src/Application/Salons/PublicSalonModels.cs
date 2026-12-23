namespace backend.Application.Salons;

public sealed record PublicSalonListItem(
    Guid Id,
    string Name,
    string Slug,
    string? Phone,
    string? CountryCode,
    string? City,
    string? Address,
    string Timezone,
    string Currency);

public sealed record PublicSalonSearchResult(
    int Page,
    int PageSize,
    int TotalCount,
    IReadOnlyList<PublicSalonListItem> Salons);

public sealed record PublicSalonBookingInfo(
    int MinAdvanceMinutes,
    int MaxAdvanceDays,
    int CancellationCutoffMinutes,
    bool AllowCustomerCancellation);

public sealed record PublicSalonServiceItem(
    Guid Id,
    Guid? CategoryId,
    string? CategoryName,
    string Name,
    string? Description,
    IReadOnlyList<PublicSalonServiceOption> StaffOptions);

public sealed record PublicSalonServiceOption(
    Guid StaffMembershipId,
    string StaffName,
    int DurationMinutes,
    decimal PriceAmount);

public sealed record PublicSalonCatalogResponse(
    PublicSalonListItem Salon,
    PublicSalonBookingInfo BookingInfo,
    IReadOnlyList<PublicSalonServiceItem> Services);