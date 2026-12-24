using backend.Application.Common.Interfaces;
using backend.Domain.Entities;
using FluentValidation.Results;
using ValidationException = backend.Application.Common.Exceptions.ValidationException;

namespace backend.Application.Bookings.Commands.CancelBooking;

public sealed class CancelBookingCommandHandler(
    IApplicationDbContext context,
    IBookingConcurrencyLock concurrencyLock,
    TimeProvider timeProvider)
    : IRequestHandler<CancelBookingCommand, BookingStatus>
{
    public Task<BookingStatus> Handle(CancelBookingCommand request, CancellationToken cancellationToken)
    {
        var executionStrategy = context.Database.CreateExecutionStrategy();
        return executionStrategy.ExecuteAsync(() => CancelBookingAsync(request, cancellationToken));
    }

    private async Task<BookingStatus> CancelBookingAsync(CancelBookingCommand request, CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        await concurrencyLock.AcquireSalonLockAsync(request.SalonId, cancellationToken);

        var booking = await context.bookings
            .Include(item => item.salon_customer)
            .Include(item => item.booking_items)
            .SingleOrDefaultAsync(item => item.id == request.BookingId && item.salon_id == request.SalonId, cancellationToken);
        if (booking is null || booking.booking_code != request.BookingCode ||
            booking.salon_customer.phone != request.CustomerPhone.Trim())
        {
            throw new ValidationException(
            [
                new ValidationFailure(nameof(request.BookingCode), "The booking could not be verified.")
            ]);
        }

        if (booking.status != BookingStatus.Confirmed)
        {
            throw new ValidationException(
            [
                new ValidationFailure(nameof(request.BookingId), "Only a confirmed booking can be cancelled.")
            ]);
        }

        var settings = await context.salon_booking_settings
            .SingleOrDefaultAsync(item => item.salon_id == request.SalonId, cancellationToken);
        if (settings is null || !settings.allow_customer_cancellation)
        {
            throw new ValidationException(
            [
                new ValidationFailure(nameof(request.BookingId), "Customer cancellation is not available for this salon.")
            ]);
        }

        var cutoff = Math.Max(0, settings.cancellation_cutoff_minutes);
        var now = timeProvider.GetUtcNow().UtcDateTime;
        if (booking.booking_items.Min(item => item.starts_at) <= now.AddMinutes(cutoff))
        {
            throw new ValidationException(
            [
                new ValidationFailure(nameof(request.BookingId), "The booking is inside the cancellation cutoff window.")
            ]);
        }

        booking.status = BookingStatus.Cancelled;
        booking.cancellation_reason = string.IsNullOrWhiteSpace(request.Reason) ? null : request.Reason.Trim();
        booking.updated_at = now;
        foreach (var item in booking.booking_items)
        {
            item.is_blocking = false;
            item.updated_at = now;
        }

        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return booking.status;
    }
}
