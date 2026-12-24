namespace backend.Application.Salons;

public sealed record SalonBusinessHourInput(short Weekday, TimeOnly OpensAt, TimeOnly ClosesAt);

public sealed record StaffWorkingHourInput(short Weekday, TimeOnly StartsAt, TimeOnly EndsAt);

public sealed record StaffServiceInput(
    Guid StaffMembershipId,
    int DurationMinutes,
    decimal PriceAmount,
    int BufferBeforeMinutes = 0,
    int BufferAfterMinutes = 0);

public sealed record StaffOfferingInput(
    Guid ServiceId,
    int DurationMinutes,
    decimal PriceAmount,
    int BufferBeforeMinutes = 0,
    int BufferAfterMinutes = 0);

public sealed record SalonProfileResponse(
    Guid Id,
    string Name,
    string Slug,
    string? Phone,
    string? Email,
    string? CountryCode,
    string? City,
    string? Address,
    string? PostalCode,
    string Timezone,
    bool IsActive);

public sealed record SalonBookingSettingsResponse(
    string Currency,
    bool AllowOnlineBooking,
    decimal DepositValue,
    int MinAdvanceMinutes,
    int MaxAdvanceDays,
    int CancellationCutoffMinutes,
    bool AllowCustomerCancellation);

public sealed record SalonStaffResponse(
    Guid MembershipId,
    Guid UserId,
    string FullName,
    string? Phone,
    string? Email,
    string? Position,
    bool CanManage,
    string? PublicName,
    string? Biography,
    bool IsBookable,
    bool AcceptsOnline,
    bool IsActive,
    IReadOnlyList<StaffWorkingHourInput> WorkingHours);

public sealed record SalonServiceResponse(
    Guid Id,
    Guid? CategoryId,
    string? CategoryName,
    string Name,
    string? Description,
    int DefaultDurationMinutes,
    decimal DefaultPriceAmount,
    decimal? DepositValue,
    bool IsActive,
    IReadOnlyList<StaffServiceInput> StaffServices);

public sealed record SalonServiceCatalogItem(
    Guid Id,
    Guid? CategoryId,
    string? CategoryName,
    string Name,
    string? Description,
    int DefaultDurationMinutes,
    decimal DefaultPriceAmount,
    decimal? DepositValue);

public sealed record StaffMyScheduleResponse(
    bool IsBookable,
    bool AcceptsOnline,
    IReadOnlyList<StaffWorkingHourInput> WorkingHours,
    IReadOnlyList<StaffOfferingInput> Offerings);

public sealed record SalonSetupResponse(
    SalonProfileResponse Salon,
    SalonBookingSettingsResponse BookingSettings,
    IReadOnlyList<SalonBusinessHourInput> BusinessHours,
    IReadOnlyList<SalonStaffResponse> Staff,
    IReadOnlyList<SalonServiceResponse> Services);

public static class SalonManagementValidation
{
    public static bool IsValidWeekday(short weekday) => weekday is >= 0 and <= 6;

    public static bool AreValidHours(IEnumerable<SalonBusinessHourInput> hours) =>
        AreValidHours(hours, hour => hour.Weekday, hour => hour.OpensAt, hour => hour.ClosesAt);

    public static bool AreValidHours(IEnumerable<StaffWorkingHourInput> hours) =>
        AreValidHours(hours, hour => hour.Weekday, hour => hour.StartsAt, hour => hour.EndsAt);

    private static bool AreValidHours<T>(
        IEnumerable<T> hours,
        Func<T, short> weekday,
        Func<T, TimeOnly> startsAt,
        Func<T, TimeOnly> endsAt)
    {
        var ranges = hours.ToArray();
        if (ranges.Any(hour => !IsValidWeekday(weekday(hour)) || startsAt(hour) >= endsAt(hour)))
        {
            return false;
        }

        return ranges
            .GroupBy(weekday)
            .All(day =>
            {
                var ordered = day.OrderBy(startsAt).ToArray();
                return ordered.Zip(ordered.Skip(1), (previous, next) => endsAt(previous) <= startsAt(next)).All(isValid => isValid);
            });
    }
}
