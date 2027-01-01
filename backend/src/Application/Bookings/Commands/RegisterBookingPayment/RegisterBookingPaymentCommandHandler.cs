using backend.Application.Common.Interfaces;
using backend.Application.Salons;
using backend.Domain.Entities;
using FluentValidation.Results;
using ValidationException = backend.Application.Common.Exceptions.ValidationException;

namespace backend.Application.Bookings.Commands.RegisterBookingPayment;

public sealed class RegisterBookingPaymentCommandHandler(
    IApplicationDbContext context,
    IBookingConcurrencyLock concurrencyLock,
    SalonManagementAccess access,
    TimeProvider timeProvider)
    : IRequestHandler<RegisterBookingPaymentCommand, BookingPaymentReceipt>
{
    public async Task<BookingPaymentReceipt> Handle(RegisterBookingPaymentCommand request, CancellationToken cancellationToken)
    {
        await access.EnsureMemberAsync(request.SalonId, cancellationToken);
        var executionStrategy = context.Database.CreateExecutionStrategy();
        return await executionStrategy.ExecuteAsync(() => RegisterPaymentAsync(request, cancellationToken));
    }

    private async Task<BookingPaymentReceipt> RegisterPaymentAsync(RegisterBookingPaymentCommand request, CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        await concurrencyLock.AcquireSalonLockAsync(request.SalonId, cancellationToken);

        var existingPayment = await context.payments
            .SingleOrDefaultAsync(payment => payment.salon_id == request.SalonId &&
                                             payment.idempotency_key == request.IdempotencyKey,
                cancellationToken);
        if (existingPayment is not null)
        {
            if (existingPayment.booking_id != request.BookingId || existingPayment.amount != request.Amount ||
                !string.Equals(existingPayment.currency, request.Currency, StringComparison.OrdinalIgnoreCase))
            {
                throw new ValidationException(
                [
                    new ValidationFailure(nameof(request.IdempotencyKey), "The idempotency key was already used for a different payment.")
                ]);
            }

            var priorAmount = await context.payments
                .Where(payment => payment.booking_id == request.BookingId && payment.paid_at.HasValue)
                .SumAsync(payment => (decimal?)payment.amount, cancellationToken) ?? 0;
            var depositAmountDue = await context.bookings
                .Where(booking => booking.id == request.BookingId && booking.salon_id == request.SalonId)
                .Select(booking => booking.deposit_amount_due)
                .SingleAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return new BookingPaymentReceipt(
                request.BookingId,
                priorAmount,
                depositAmountDue,
                priorAmount >= depositAmountDue,
                ToReceipt(existingPayment));
        }

        var booking = await context.bookings
            .Include(item => item.payments)
            .SingleOrDefaultAsync(item => item.id == request.BookingId && item.salon_id == request.SalonId, cancellationToken);
        var now = timeProvider.GetUtcNow().UtcDateTime;
        if (booking is null || booking.status != BookingStatus.Confirmed)
        {
            throw new ValidationException(
            [
                new ValidationFailure(nameof(request.BookingId), "The booking is not available for payment.")
            ]);
        }

        if (booking.deposit_amount_due <= 0 || booking.hold_expires_at is null ||
            now >= booking.hold_expires_at || request.PaidAt > booking.hold_expires_at || request.PaidAt > now)
        {
            throw new ValidationException(
            [
                new ValidationFailure(nameof(request.PaidAt), "The deposit payment deadline has passed.")
            ]);
        }

        if (!string.Equals(request.Currency, booking.currency, StringComparison.OrdinalIgnoreCase))
        {
            throw new ValidationException(
            [
                new ValidationFailure(nameof(request.Currency), "The payment currency does not match the booking currency.")
            ]);
        }

        var amountPaid = booking.payments.Where(payment => payment.paid_at.HasValue).Sum(payment => payment.amount);
        if (request.Amount > booking.deposit_amount_due - amountPaid)
        {
            throw new ValidationException(
            [
                new ValidationFailure(nameof(request.Amount), "The payment exceeds the outstanding deposit amount.")
            ]);
        }

        var payment = new Payment
        {
            id = Guid.NewGuid(),
            salon_id = request.SalonId,
            booking_id = request.BookingId,
            provider = request.Provider,
            provider_reference = request.ProviderReference,
            idempotency_key = request.IdempotencyKey,
            amount = request.Amount,
            currency = booking.currency,
            paid_at = request.PaidAt,
            metadata = "{}",
            created_at = now,
            updated_at = now
        };
        context.payments.Add(payment);

        amountPaid += request.Amount;
        if (amountPaid >= booking.deposit_amount_due)
        {
            booking.hold_expires_at = null;
            booking.updated_at = now;
        }

        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new BookingPaymentReceipt(
            booking.id,
            amountPaid,
            booking.deposit_amount_due,
            amountPaid >= booking.deposit_amount_due,
            ToReceipt(payment));
    }

    private static PaymentTransactionReceipt ToReceipt(Payment payment) => new(
        payment.id,
        payment.amount,
        payment.currency,
        payment.paid_at,
        payment.provider,
        payment.provider_reference);
}
