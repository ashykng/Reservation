using backend.Application.Bookings;
using backend.Application.Bookings.Commands.CancelBooking;
using backend.Application.Bookings.Commands.CreateBooking;
using backend.Application.Bookings.Commands.ExpireUnpaidBookings;
using backend.Application.Bookings.Commands.RegisterBookingPayment;
using backend.Application.Bookings.Queries.FindBookingAvailability;
using backend.Application.Bookings.Queries.FindBookingForCancellation;
using backend.Application.Bookings.Queries.GetBookingPaymentHistory;
using backend.Application.Common.Exceptions;
using backend.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace backend.Application.FunctionalTests.Bookings;

public sealed class BookingWorkflowTests : TestBase
{
    [Test]
    public async Task AvailabilityAndCreationPersistSequentialServiceSnapshotsAndBlockTheNextSlot()
    {
        var scenario = await SalonScenarioBuilder.CreateAsync();
        var availability = await FindAvailabilityAsync(scenario);

        availability.ShouldNotBeNull();
        availability.Currency.ShouldBe("USD");
        availability.TotalPrice.ShouldBe(180m);
        availability.DepositAmountDue.ShouldBe(15m);
        availability.Items.Count.ShouldBe(2);
        availability.Items[0].StartsAt.ShouldBe(availability.StartsAt);
        availability.Items[1].StartsAt.ShouldBe(availability.Items[0].EndsAt);
        availability.EstimatedEndAt.ShouldBe(availability.StartsAt.AddMinutes(50));

        var receipt = await TestApp.SendAsync(CreateBookingCommand(scenario));

        receipt.Status.ShouldBe(nameof(BookingStatus.Confirmed));
        receipt.TotalPrice.ShouldBe(180m);
        receipt.DepositAmountDue.ShouldBe(15m);
        receipt.Currency.ShouldBe("USD");
        receipt.EstimatedEndAt.ShouldBe(receipt.StartsAt.AddMinutes(50));
        receipt.PaymentDueAt.ShouldNotBeNull();

        var booking = await TestApp.FindAsync<Booking>(receipt.Id);
        booking.ShouldNotBeNull();
        booking.status.ShouldBe(BookingStatus.Confirmed);
        booking.booking_code.ShouldBe(receipt.BookingCode);
        booking.hold_expires_at.ShouldBe(booking.created_at.AddMinutes(5));
        booking.confirmed_at.ShouldBe(booking.created_at);

        var items = await TestApp.QueryAsync(context => context.booking_items
            .Where(item => item.booking_id == receipt.Id)
            .OrderBy(item => item.sequence_no)
            .Select(item => new
            {
                item.service_id,
                item.sequence_no,
                item.service_name_snapshot,
                item.duration_minutes,
                item.price_amount,
                item.is_blocking,
                BusyStart = item.busy_period.LowerBound,
                BusyEnd = item.busy_period.UpperBound
            })
            .ToArrayAsync());

        items.Length.ShouldBe(2);
        items[0].service_id.ShouldBe(scenario.FirstServiceId);
        items[0].sequence_no.ShouldBe((short)1);
        items[0].service_name_snapshot.ShouldBe("Hair Styling");
        items[0].duration_minutes.ShouldBe(30);
        items[0].price_amount.ShouldBe(100m);
        items[0].is_blocking.ShouldBeTrue();
        items[0].BusyStart.ShouldBe(receipt.Items[0].StartsAt);
        items[0].BusyEnd.ShouldBe(receipt.Items[0].EndsAt);
        items[1].service_id.ShouldBe(scenario.SecondServiceId);
        items[1].sequence_no.ShouldBe((short)2);
        items[1].service_name_snapshot.ShouldBe("Hair Treatment");
        items[1].duration_minutes.ShouldBe(20);
        items[1].price_amount.ShouldBe(80m);

        var nextAvailability = await FindAvailabilityAsync(scenario);
        nextAvailability.ShouldNotBeNull();
        nextAvailability.StartsAt.ShouldBeGreaterThanOrEqualTo(receipt.EstimatedEndAt);
    }

    [Test]
    public async Task ManualDepositPaymentIsIdempotentAndPreventsExpiry()
    {
        var scenario = await SalonScenarioBuilder.CreateAsync();
        var booking = await TestApp.SendAsync(CreateBookingCommand(scenario));
        TestApp.SetCurrentUser(scenario.StaffIdentityId);
        var payment = new RegisterBookingPaymentCommand(
            scenario.SalonId,
            booking.Id,
            "manual",
            "cash-receipt-1",
            "deposit-payment-1",
            booking.DepositAmountDue,
            booking.Currency,
            DateTime.UtcNow);

        var firstReceipt = await TestApp.SendAsync(payment);
        var repeatedReceipt = await TestApp.SendAsync(payment);

        firstReceipt.DepositPaid.ShouldBeTrue();
        firstReceipt.Payment.Amount.ShouldBe(booking.DepositAmountDue);
        firstReceipt.Payment.Reference.ShouldBe("cash-receipt-1");
        repeatedReceipt.ShouldBe(firstReceipt);
        (await TestApp.CountAsync<Payment>()).ShouldBe(1);
        (await TestApp.FindAsync<Booking>(booking.Id))!.hold_expires_at.ShouldBeNull();

        var paymentHistory = await TestApp.SendAsync(new GetBookingPaymentHistoryQuery(scenario.SalonId, booking.Id));
        paymentHistory.ShouldNotBeNull();
        paymentHistory.AmountPaid.ShouldBe(booking.DepositAmountDue);
        paymentHistory.Payments.ShouldHaveSingleItem();
        paymentHistory.Payments[0].Reference.ShouldBe("cash-receipt-1");

        var expiredCount = await TestApp.SendAsync(new ExpireUnpaidBookingsCommand());
        expiredCount.ShouldBe(0);
        (await TestApp.FindAsync<Booking>(booking.Id))!.status.ShouldBe(BookingStatus.Confirmed);

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(payment with
        {
            Amount = booking.DepositAmountDue - 1
        }));
    }

    [Test]
    public async Task AppointmentAtLeastThirtyMinutesAwayGetsThirtyMinutePaymentWindow()
    {
        var scenario = await SalonScenarioBuilder.CreateAsync(minAdvanceMinutes: 60);
        var receipt = await TestApp.SendAsync(CreateBookingCommand(scenario));
        var booking = await TestApp.FindAsync<Booking>(receipt.Id);

        receipt.PaymentDueAt.ShouldNotBeNull();
        booking.ShouldNotBeNull();
        booking.hold_expires_at.ShouldBe(booking.created_at.AddMinutes(30));
    }

    [Test]
    public async Task PartialPaymentDoesNotCancelExpiryOfTheOutstandingDeposit()
    {
        var scenario = await SalonScenarioBuilder.CreateAsync();
        var booking = await TestApp.SendAsync(CreateBookingCommand(scenario));
        TestApp.SetCurrentUser(scenario.StaffIdentityId);
        var paymentReceipt = await TestApp.SendAsync(new RegisterBookingPaymentCommand(
            scenario.SalonId,
            booking.Id,
            "manual",
            "partial-cash-receipt",
            "partial-deposit-payment",
            5,
            booking.Currency,
            DateTime.UtcNow));

        paymentReceipt.DepositPaid.ShouldBeFalse();
        (await TestApp.FindAsync<Booking>(booking.Id))!.hold_expires_at.ShouldNotBeNull();

        await TestApp.ExecuteDbContextAsync(async context =>
        {
            var persisted = await context.bookings.SingleAsync(item => item.id == booking.Id);
            persisted.hold_expires_at = DateTime.UtcNow.AddSeconds(-1);
        });

        (await TestApp.SendAsync(new ExpireUnpaidBookingsCommand())).ShouldBe(1);
        (await TestApp.FindAsync<Booking>(booking.Id))!.status.ShouldBe(BookingStatus.Expired);
        (await TestApp.CountAsync<Payment>()).ShouldBe(1);
    }

    [Test]
    public async Task BookingWithoutDepositHasNoPaymentDeadlineOrExpiryHold()
    {
        var scenario = await SalonScenarioBuilder.CreateAsync(requireDeposit: false);
        var receipt = await TestApp.SendAsync(CreateBookingCommand(scenario));
        var booking = await TestApp.FindAsync<Booking>(receipt.Id);

        receipt.DepositAmountDue.ShouldBe(0);
        receipt.PaymentDueAt.ShouldBeNull();
        booking.ShouldNotBeNull();
        booking.hold_expires_at.ShouldBeNull();
        (await TestApp.SendAsync(new ExpireUnpaidBookingsCommand())).ShouldBe(0);
        booking.status.ShouldBe(BookingStatus.Confirmed);
    }

    [Test]
    public async Task CancellationVerifiesCustomerAndReleasesStaffAvailability()
    {
        var scenario = await SalonScenarioBuilder.CreateAsync();
        var booking = await TestApp.SendAsync(CreateBookingCommand(scenario));

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(new CancelBookingCommand(
            scenario.SalonId,
            booking.Id,
            booking.BookingCode,
            "+10000000000",
            null)));

        var status = await TestApp.SendAsync(new CancelBookingCommand(
            scenario.SalonId,
            booking.Id,
            booking.BookingCode,
            "+15551110000",
            "  Customer request  "));

        status.ShouldBe(BookingStatus.Cancelled);
        var persistedBooking = await TestApp.FindAsync<Booking>(booking.Id);
        persistedBooking!.status.ShouldBe(BookingStatus.Cancelled);
        persistedBooking.cancellation_reason.ShouldBe("Customer request");

        var blockingItems = await TestApp.QueryAsync(context => context.booking_items
            .Where(item => item.booking_id == booking.Id)
            .Select(item => item.is_blocking)
            .ToArrayAsync());
        blockingItems.ShouldAllBe(blocking => !blocking);

        var availableAgain = await FindAvailabilityAsync(scenario);
        availableAgain.ShouldNotBeNull();
        availableAgain.StartsAt.ShouldBeLessThan(booking.EstimatedEndAt);

        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(new CancelBookingCommand(
            scenario.SalonId,
            booking.Id,
            booking.BookingCode,
            "+15551110000",
            null)));
    }

    [Test]
    public async Task ExpirationReleasesAnUnpaidBookingAndItsCapacity()
    {
        var scenario = await SalonScenarioBuilder.CreateAsync();
        var booking = await TestApp.SendAsync(CreateBookingCommand(scenario));
        await TestApp.ExecuteDbContextAsync(async context =>
        {
            var persisted = await context.bookings.SingleAsync(item => item.id == booking.Id);
            persisted.hold_expires_at = DateTime.UtcNow.AddSeconds(-1);
        });

        var expiredCount = await TestApp.SendAsync(new ExpireUnpaidBookingsCommand());

        expiredCount.ShouldBe(1);
        var expiredBooking = await TestApp.FindAsync<Booking>(booking.Id);
        expiredBooking!.status.ShouldBe(BookingStatus.Expired);
        var blockingItems = await TestApp.QueryAsync(context => context.booking_items
            .Where(item => item.booking_id == booking.Id)
            .Select(item => item.is_blocking)
            .ToArrayAsync());
        blockingItems.ShouldAllBe(blocking => !blocking);

        (await TestApp.SendAsync(new ExpireUnpaidBookingsCommand())).ShouldBe(0);
        var availableAgain = await FindAvailabilityAsync(scenario);
        availableAgain.ShouldNotBeNull();
        availableAgain.StartsAt.ShouldBeLessThan(booking.EstimatedEndAt);
    }

    [Test]
    public async Task AvailabilityExcludesSalonClosuresAndStaffTimeOff()
    {
        var scenario = await SalonScenarioBuilder.CreateAsync();
        var initialAvailability = await FindAvailabilityAsync(scenario);
        initialAvailability.ShouldNotBeNull();

        var closureEndsAt = initialAvailability.EstimatedEndAt.AddMinutes(30);
        await TestApp.AddAsync(new SalonClosure
        {
            id = Guid.NewGuid(),
            salon_id = scenario.SalonId,
            starts_at = initialAvailability.StartsAt.AddMinutes(-1),
            ends_at = closureEndsAt,
            reason = "Private event",
            created_at = DateTime.UtcNow
        });

        var afterClosure = await FindAvailabilityAsync(scenario);
        afterClosure.ShouldNotBeNull();
        afterClosure.StartsAt.ShouldBeGreaterThanOrEqualTo(closureEndsAt);

        var timeOffEndsAt = afterClosure.EstimatedEndAt.AddMinutes(30);
        await TestApp.AddAsync(new StaffTimeOff
        {
            id = Guid.NewGuid(),
            salon_id = scenario.SalonId,
            staff_membership_id = scenario.StaffMembershipId,
            starts_at = afterClosure.StartsAt.AddMinutes(-1),
            ends_at = timeOffEndsAt,
            reason = "Personal leave",
            created_at = DateTime.UtcNow
        });

        var afterTimeOff = await FindAvailabilityAsync(scenario);
        afterTimeOff.ShouldNotBeNull();
        afterTimeOff.StartsAt.ShouldBeGreaterThanOrEqualTo(timeOffEndsAt);
    }

    [Test]
    public async Task ConcurrentBookingsForTheSameStaffAreSerializedWithoutOverlapping()
    {
        var scenario = await SalonScenarioBuilder.CreateAsync();

        var bookings = await Task.WhenAll(
            TestApp.SendAsync(CreateBookingCommand(scenario)),
            TestApp.SendAsync(CreateBookingCommand(scenario)));

        bookings.Length.ShouldBe(2);
        var orderedBookings = bookings.OrderBy(booking => booking.StartsAt).ToArray();
        orderedBookings[0].EstimatedEndAt.ShouldBeLessThanOrEqualTo(orderedBookings[1].StartsAt);
        (await TestApp.CountAsync<Booking>()).ShouldBe(2);
        (await TestApp.CountAsync<BookingItem>()).ShouldBe(4);
    }

    [Test]
    public async Task TelegramLookupFindsBookingByCodeAndPhone()
    {
        var scenario = await SalonScenarioBuilder.CreateAsync();
        var booking = await TestApp.SendAsync(CreateBookingCommand(scenario));

        var lookup = await TestApp.SendAsync(new FindBookingForCancellationQuery(
            booking.BookingCode.ToLowerInvariant(),
            "+15551110000"));

        lookup.ShouldNotBeNull();
        lookup!.BookingId.ShouldBe(booking.Id);
        lookup.SalonId.ShouldBe(scenario.SalonId);

        var wrongLookup = await TestApp.SendAsync(new FindBookingForCancellationQuery(
            booking.BookingCode,
            "+10000000000"));

        wrongLookup.ShouldBeNull();
    }

    private static Task<BookingAvailability?> FindAvailabilityAsync(SalonScenario scenario) =>
        TestApp.SendAsync(new FindBookingAvailabilityQuery(
            scenario.SalonId,
            [new(scenario.FirstServiceId), new(scenario.SecondServiceId)]));

    private static CreateBookingCommand CreateBookingCommand(SalonScenario scenario) => new(
        scenario.SalonId,
        "Booking Customer",
        "+15551110000",
        null,
        [new(scenario.FirstServiceId), new(scenario.SecondServiceId)],
        null);
}
