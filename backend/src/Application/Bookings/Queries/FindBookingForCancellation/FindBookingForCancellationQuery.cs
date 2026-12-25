using backend.Application.Common.Interfaces;

namespace backend.Application.Bookings.Queries.FindBookingForCancellation;

public sealed record BookingCancellationLookup(Guid BookingId, Guid SalonId);

public sealed record FindBookingForCancellationQuery(string BookingCode, string CustomerPhone)
    : IRequest<BookingCancellationLookup?>;

public sealed class FindBookingForCancellationQueryHandler(IApplicationDbContext context)
    : IRequestHandler<FindBookingForCancellationQuery, BookingCancellationLookup?>
{
    public async Task<BookingCancellationLookup?> Handle(
        FindBookingForCancellationQuery request,
        CancellationToken cancellationToken)
    {
        var code = request.BookingCode.Trim().ToUpperInvariant();
        var phone = request.CustomerPhone.Trim();

        var matches = await context.bookings
            .AsNoTracking()
            .Include(booking => booking.salon_customer)
            .Where(booking => booking.booking_code == code &&
                              booking.salon_customer.phone == phone)
            .Select(booking => new BookingCancellationLookup(booking.id, booking.salon_id))
            .Take(2)
            .ToListAsync(cancellationToken);

        return matches.Count == 1 ? matches[0] : null;
    }
}
