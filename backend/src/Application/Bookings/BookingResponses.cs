namespace backend.Application.Bookings;

public sealed record BookingReceipt(
    Guid Id,
    string BookingCode,
    string Status,
    DateTime StartsAt,
    DateTime EstimatedEndAt,
    decimal TotalPrice,
    decimal DepositAmountDue,
    string Currency,
    DateTime? PaymentDueAt,
    IReadOnlyList<BookingScheduledItem> Items);

public sealed record BookingPaymentReceipt(
    Guid BookingId,
    decimal AmountPaid,
    decimal DepositAmountDue,
    bool DepositPaid,
    PaymentTransactionReceipt Payment);

public sealed record BookingPaymentHistory(
    Guid BookingId,
    decimal DepositAmountDue,
    decimal AmountPaid,
    string Currency,
    IReadOnlyList<PaymentTransactionReceipt> Payments);

public sealed record PaymentTransactionReceipt(
    Guid PaymentId,
    decimal Amount,
    string Currency,
    DateTime? PaidAt,
    string Method,
    string? Reference);