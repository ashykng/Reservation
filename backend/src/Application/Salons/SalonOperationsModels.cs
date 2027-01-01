namespace backend.Application.Salons;

public sealed record SalonCalendarBooking(
    Guid BookingId,
    string BookingCode,
    string Status,
    string CustomerName,
    string CustomerPhone,
    string? CustomerEmail,
    string? CustomerNote,
    string? InternalNote,
    DateTime StartsAt,
    DateTime EstimatedEndAt,
    decimal TotalPrice,
    decimal DepositAmountDue,
    decimal AmountPaid,
    string Currency,
    IReadOnlyList<SalonCalendarBookingItem> Items);

public sealed record SalonCalendarBookingItem(
    Guid ServiceId,
    string ServiceName,
    Guid StaffMembershipId,
    string StaffName,
    DateTime StartsAt,
    int DurationMinutes,
    decimal PriceAmount);

public sealed record SalonClosureResponse(Guid Id, DateTime StartsAt, DateTime EndsAt, string? Reason);

public sealed record StaffTimeOffResponse(Guid Id, Guid StaffMembershipId, DateTime StartsAt, DateTime EndsAt, string? Reason);
