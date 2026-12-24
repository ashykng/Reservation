using backend.Application.Common.Interfaces;
using backend.Domain.Entities;

namespace backend.Application.Bookings.Commands.ExpireUnpaidBookings;

public sealed class ExpireUnpaidBookingsCommandHandler(
    IApplicationDbContext context,
    IBookingConcurrencyLock concurrencyLock,
    TimeProvider timeProvider)
    : IRequestHandler<ExpireUnpaidBookingsCommand, int>
{
    public async Task<int> Handle(ExpireUnpaidBookingsCommand request, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var salonIds = await context.bookings
            .Where(booking => booking.status_info.code == nameof(BookingStatus.Confirmed) && booking.hold_expires_at <= now)
            .Select(booking => booking.salon_id)
            .Distinct()
            .ToListAsync(cancellationToken);
        var expiredCount = 0;

        foreach (var salonId in salonIds)
        {
            var executionStrategy = context.Database.CreateExecutionStrategy();
            expiredCount += await executionStrategy.ExecuteAsync(() => ExpireSalonBookingsAsync(salonId, now, cancellationToken));
        }

        return expiredCount;
    }

    private async Task<int> ExpireSalonBookingsAsync(Guid salonId, DateTime now, CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        await concurrencyLock.AcquireSalonLockAsync(salonId, cancellationToken);

        var expiredBookings = await context.bookings
            .Include(booking => booking.payments)
            .Include(booking => booking.booking_items)
            .Where(booking => booking.salon_id == salonId && booking.status_info.code == nameof(BookingStatus.Confirmed) &&
                              booking.hold_expires_at <= now)
            .ToListAsync(cancellationToken);
        var expiredCount = 0;

        foreach (var booking in expiredBookings.Where(booking =>
                     booking.payments.Where(payment => payment.paid_at.HasValue).Sum(payment => payment.amount) <
                     booking.deposit_amount_due))
        {
            booking.status = BookingStatus.Expired;
            booking.updated_at = now;
            foreach (var item in booking.booking_items)
            {
                item.is_blocking = false;
                item.updated_at = now;
            }

            expiredCount++;
        }

        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return expiredCount;
    }
}
