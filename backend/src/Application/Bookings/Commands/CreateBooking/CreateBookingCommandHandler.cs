using System.Security.Cryptography;
using backend.Application.Bookings;
using backend.Application.Common.Interfaces;
using backend.Domain.Entities;
using FluentValidation.Results;
using NpgsqlTypes;
using ValidationException = backend.Application.Common.Exceptions.ValidationException;

namespace backend.Application.Bookings.Commands.CreateBooking;

public sealed class @CreateBookingCommandHandler(
    IApplicationDbContext context,
    IBookingConcurrencyLock concurrencyLock,
    BookingScheduleService scheduleService,
    TimeProvider timeProvider)
    : IRequestHandler<CreateBookingCommand, BookingReceipt>
{
    public Task<BookingReceipt> Handle(CreateBookingCommand request, CancellationToken cancellationToken)
    {
        var executionStrategy = context.Database.CreateExecutionStrategy();
        return executionStrategy.ExecuteAsync(() => CreateBookingAsync(request, cancellationToken));
    }

    private async Task<BookingReceipt> CreateBookingAsync(CreateBookingCommand request, CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        await concurrencyLock.AcquireSalonLockAsync(request.SalonId, cancellationToken);

        var availability = await scheduleService.FindEarliestAsync(request.SalonId, request.Services, cancellationToken);
        if (availability is null)
        {
            throw new ValidationException(
            [
                new ValidationFailure(nameof(request.Services), "No valid time is available for the selected services.")
            ]);
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var paymentDueAt = BookingDepositDeadline.Calculate(now, availability.StartsAt, availability.DepositAmountDue);

        var phone = request.CustomerPhone.Trim();
        var customer = await context.salon_customers
            .SingleOrDefaultAsync(item => item.salon_id == request.SalonId && item.phone == phone, cancellationToken);
        if (customer is null)
        {
            customer = new SalonCustomer
            {
                id = Guid.NewGuid(),
                salon_id = request.SalonId,
                full_name = request.CustomerName.Trim(),
                phone = phone,
                email = string.IsNullOrWhiteSpace(request.CustomerEmail) ? null : request.CustomerEmail.Trim(),
                created_at = now,
                updated_at = now
            };
            context.salon_customers.Add(customer);
        }
        else
        {
            customer.full_name = request.CustomerName.Trim();
            customer.email = string.IsNullOrWhiteSpace(request.CustomerEmail) ? null : request.CustomerEmail.Trim();
            customer.updated_at = now;
        }

        var booking = new Booking
        {
            id = Guid.NewGuid(),
            salon_id = request.SalonId,
            customer_id = customer.id,
            booking_code = CreateBookingCode(),
            status = BookingStatus.Confirmed,
            source = request.Source,
            currency = availability.Currency,
            total_price_amount = availability.TotalPrice,
            deposit_amount_due = availability.DepositAmountDue,
            customer_note = request.CustomerNote,
            hold_expires_at = paymentDueAt,
            confirmed_at = now,
            created_at = now,
            updated_at = now
        };

        for (var index = 0; index < availability.Items.Count; index++)
        {
            var item = availability.Items[index];
            booking.booking_items.Add(new BookingItem
            {
                id = Guid.NewGuid(),
                salon_id = request.SalonId,
                booking_id = booking.id,
                service_id = item.ServiceId,
                staff_membership_id = item.StaffMembershipId,
                sequence_no = checked((short)(index + 1)),
                service_name_snapshot = item.ServiceName,
                duration_minutes = item.DurationMinutes,
                price_amount = item.PriceAmount,
                buffer_before_minutes = item.BufferBeforeMinutes,
                buffer_after_minutes = item.BufferAfterMinutes,
                starts_at = item.StartsAt,
                busy_period = new NpgsqlRange<DateTime>(
                    item.StartsAt.AddMinutes(-item.BufferBeforeMinutes),
                    true,
                    item.EndsAt.AddMinutes(item.BufferAfterMinutes),
                    false),
                is_blocking = true,
                created_at = now,
                updated_at = now
            });
        }

        context.bookings.Add(booking);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new BookingReceipt(
            booking.id,
            booking.booking_code,
            booking.status.ToString(),
            availability.StartsAt,
            availability.EstimatedEndAt,
            booking.total_price_amount,
            booking.deposit_amount_due,
            booking.currency,
            booking.hold_expires_at,
            availability.Items);
    }

    private static string CreateBookingCode() => Convert.ToHexString(RandomNumberGenerator.GetBytes(16));

}
