namespace backend.Domain.Entities;

public enum BookingStatus
{
    Confirmed,
    Cancelled,
    Expired
}

public static class BookingStatusLookup
{
    public static readonly Guid CategoryId = Guid.Parse("d1ad15f7-dcf8-48df-a41d-9a2219a1a001");
    public static readonly Guid ConfirmedId = Guid.Parse("d1ad15f7-dcf8-48df-a41d-9a2219a1a002");
    public static readonly Guid CancelledId = Guid.Parse("d1ad15f7-dcf8-48df-a41d-9a2219a1a003");
    public static readonly Guid ExpiredId = Guid.Parse("d1ad15f7-dcf8-48df-a41d-9a2219a1a004");

    public static Guid ToId(BookingStatus status) => status switch
    {
        BookingStatus.Confirmed => ConfirmedId,
        BookingStatus.Cancelled => CancelledId,
        BookingStatus.Expired => ExpiredId,
        _ => throw new ArgumentOutOfRangeException(nameof(status), status, null)
    };

    public static BookingStatus FromId(Guid id) => id switch
    {
        var value when value == ConfirmedId => BookingStatus.Confirmed,
        var value when value == CancelledId => BookingStatus.Cancelled,
        var value when value == ExpiredId => BookingStatus.Expired,
        _ => throw new ArgumentOutOfRangeException(nameof(id), id, "Unknown booking status ID.")
    };

    public static bool IsBookingStatus(Guid id) => id == ConfirmedId || id == CancelledId || id == ExpiredId;
}