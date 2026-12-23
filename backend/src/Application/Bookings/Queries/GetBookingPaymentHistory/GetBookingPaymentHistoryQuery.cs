using backend.Application.Bookings;
using backend.Application.Common.Interfaces;
using backend.Application.Salons;

namespace backend.Application.Bookings.Queries.GetBookingPaymentHistory;

public sealed record GetBookingPaymentHistoryQuery(Guid SalonId, Guid BookingId)
    : IRequest<BookingPaymentHistory?>;

public sealed class GetBookingPaymentHistoryQueryValidator : AbstractValidator<GetBookingPaymentHistoryQuery>
{
    public GetBookingPaymentHistoryQueryValidator()
    {
        RuleFor(query => query.SalonId).NotEmpty();
        RuleFor(query => query.BookingId).NotEmpty();
    }
}

public sealed class GetBookingPaymentHistoryQueryHandler(
    IApplicationDbContext context,
    SalonManagementAccess access)
    : IRequestHandler<GetBookingPaymentHistoryQuery, BookingPaymentHistory?>
{
    public async Task<BookingPaymentHistory?> Handle(
        GetBookingPaymentHistoryQuery request,
        CancellationToken cancellationToken)
    {
        await access.EnsureMemberAsync(request.SalonId, cancellationToken);
        var booking = await context.bookings
            .AsNoTracking()
            .Include(item => item.payments)
            .SingleOrDefaultAsync(item => item.salon_id == request.SalonId && item.id == request.BookingId,
                cancellationToken);

        if (booking is null)
        {
            return null;
        }

        var payments = booking.payments
            .OrderBy(payment => payment.created_at)
            .Select(payment => new PaymentTransactionReceipt(
                payment.id,
                payment.amount,
                payment.currency,
                payment.paid_at,
                payment.provider,
                payment.provider_reference))
            .ToArray();
        var paidAmount = payments.Where(payment => payment.PaidAt.HasValue).Sum(payment => payment.Amount);
        return new BookingPaymentHistory(
            booking.id,
            booking.deposit_amount_due,
            paidAmount,
            booking.currency,
            payments);
    }
}