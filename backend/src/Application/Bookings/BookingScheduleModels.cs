namespace backend.Application.Bookings;

public sealed record BookingServiceSelection(Guid ServiceId, Guid? StaffMembershipId = null);

public sealed record BookingTimeInterval(DateTime StartsAt, DateTime EndsAt);

public sealed record BookingScheduledItem(
    Guid ServiceId,
    Guid StaffMembershipId,
    string ServiceName,
    DateTime StartsAt,
    DateTime EndsAt,
    int DurationMinutes,
    decimal PriceAmount,
    int BufferBeforeMinutes,
    int BufferAfterMinutes,
    decimal DepositAmountDue);

public sealed record BookingAvailability(
    DateTime StartsAt,
    DateTime EstimatedEndAt,
    decimal TotalPrice,
    decimal DepositAmountDue,
    string Currency,
    IReadOnlyList<BookingScheduledItem> Items);

public sealed record BookingSchedulingOption(
    Guid ServiceId,
    Guid StaffMembershipId,
    string ServiceName,
    int DurationMinutes,
    decimal PriceAmount,
    int BufferBeforeMinutes,
    int BufferAfterMinutes,
    decimal DepositAmountDue,
    IReadOnlyList<BookingTimeInterval> WorkingIntervals,
    IReadOnlyList<BookingTimeInterval> BookedIntervals);