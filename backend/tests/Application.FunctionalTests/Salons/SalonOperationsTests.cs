using backend.Application.Bookings.Commands.CreateBooking;
using backend.Application.Salons.Commands.ManageSalonOperations;
using backend.Application.Salons.Queries.GetSalonCalendar;
using backend.Application.Salons.Queries.GetSalonClosures;
using backend.Application.Salons.Queries.GetStaffTimeOff;
using backend.Application.Common.Exceptions;
using backend.Application.Salons;
using backend.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace backend.Application.FunctionalTests.Salons;

public sealed class SalonOperationsTests : TestBase
{
    [Test]
    public async Task CalendarAndTimeOffAreScopedAndClosuresCannotBlockConfirmedBookings()
    {
        var scenario = await SalonScenarioBuilder.CreateAsync(requireDeposit: false);
        var booking = await TestApp.SendAsync(new CreateBookingCommand(
            scenario.SalonId,
            "Calendar Customer",
            "+15551112222",
            null,
            [new(scenario.FirstServiceId), new(scenario.SecondServiceId)],
            "Appointment note"));
        var query = new GetSalonCalendarQuery(
            scenario.SalonId,
            booking.StartsAt.AddDays(-1),
            booking.EstimatedEndAt.AddDays(1),
            null);

        var calendar = await TestApp.SendAsync(query);
        calendar.ShouldHaveSingleItem();
        calendar[0].BookingId.ShouldBe(booking.Id);
        calendar[0].CustomerName.ShouldBe("Calendar Customer");
        calendar[0].Items.Count.ShouldBe(2);

        TestApp.SetCurrentUser(scenario.StaffIdentityId);
        (await TestApp.SendAsync(query)).ShouldHaveSingleItem();
        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(new CreateStaffTimeOffCommand(
            scenario.SalonId,
            scenario.StaffMembershipId,
            booking.StartsAt,
            booking.EstimatedEndAt,
            "Conflicting leave")));

        var leaveStart = booking.EstimatedEndAt.AddHours(2);
        var leaveId = await TestApp.SendAsync(new CreateStaffTimeOffCommand(
            scenario.SalonId,
            scenario.StaffMembershipId,
            leaveStart,
            leaveStart.AddHours(1),
            "Personal leave"));
        var leaveList = await TestApp.SendAsync(new GetStaffTimeOffQuery(scenario.SalonId, scenario.StaffMembershipId));
        leaveList.ShouldNotBeNull();
        leaveList.ShouldContain(item => item.Id == leaveId);

        TestApp.SetCurrentUser(scenario.OwnerIdentityId);
        await Should.ThrowAsync<ValidationException>(() => TestApp.SendAsync(new CreateSalonClosureCommand(
            scenario.SalonId,
            booking.StartsAt,
            booking.EstimatedEndAt,
            "Conflicts with appointment")));

        var closureId = await TestApp.SendAsync(new CreateSalonClosureCommand(
            scenario.SalonId,
            leaveStart.AddHours(2),
            leaveStart.AddHours(3),
            "Private event"));
        var closures = await TestApp.SendAsync(new GetSalonClosuresQuery(scenario.SalonId));
        closures.ShouldContain(item => item.Id == closureId);

        (await TestApp.SendAsync(new DeleteSalonClosureCommand(scenario.SalonId, closureId))).ShouldBeTrue();
        (await TestApp.SendAsync(new DeleteStaffTimeOffCommand(
            scenario.SalonId, scenario.StaffMembershipId, leaveId))).ShouldBeTrue();
    }

    [Test]
    public async Task ManagersCanDeactivateStaffAndServicesWithoutDeletingBookingHistory()
    {
        var scenario = await SalonScenarioBuilder.CreateAsync(requireDeposit: false);
        var booking = await TestApp.SendAsync(new CreateBookingCommand(
            scenario.SalonId,
            "Existing Customer",
            "+15551113333",
            null,
            [new(scenario.FirstServiceId)],
            null));

        var deactivated = await TestApp.SendAsync(new UpdateSalonStaffCommand(
            scenario.SalonId,
            scenario.StaffMembershipId,
            "Mina",
            "Updated profile",
            "#D45A90",
            true,
            true,
            false));
        deactivated.ShouldBeTrue();
        (await TestApp.FindAsync<Booking>(booking.Id)).ShouldNotBeNull();
        TestApp.SetCurrentUser(scenario.StaffIdentityId);
        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync(new GetSalonCalendarQuery(
            scenario.SalonId,
            booking.StartsAt.AddDays(-1),
            booking.EstimatedEndAt.AddDays(1),
            null)));

        TestApp.SetCurrentUser(scenario.OwnerIdentityId);
        (await TestApp.SendAsync(new UpdateSalonStaffCommand(
            scenario.SalonId,
            scenario.StaffMembershipId,
            "Mina",
            "Updated profile",
            "#D45A90",
            true,
            true,
            true))).ShouldBeTrue();

        var disabledService = await TestApp.SendAsync(new UpdateSalonServiceCommand(
            scenario.SalonId,
            scenario.FirstServiceId,
            "Hair Styling",
            "Wash and styling",
            "Hair",
            30,
            100,
            null,
            false,
            []));
        disabledService.ShouldBeTrue();
        var catalog = await TestApp.QueryAsync(context => context.services
            .Where(service => service.salon_id == scenario.SalonId && service.is_active)
            .Select(service => service.id)
            .ToArrayAsync());
        catalog.ShouldNotContain(scenario.FirstServiceId);
        (await TestApp.FindAsync<Booking>(booking.Id)).ShouldNotBeNull();

        (await TestApp.SendAsync(new UpdateSalonServiceCommand(
            scenario.SalonId,
            scenario.FirstServiceId,
            "Hair Styling Updated",
            "Updated service details",
            "Hair",
            40,
            120,
            null,
            true,
            [new(scenario.StaffMembershipId, 40, 120, 5, 10)]))).ShouldBeTrue();
        var updatedBookingItem = await TestApp.QueryAsync(context => context.booking_items
            .Where(item => item.booking_id == booking.Id && item.service_id == scenario.FirstServiceId)
            .Select(item => new { item.duration_minutes, item.price_amount })
            .SingleAsync());
        updatedBookingItem.duration_minutes.ShouldBe(30);
        updatedBookingItem.price_amount.ShouldBe(100);

        var updatedStaffService = await TestApp.QueryAsync(context => context.staff_services
            .SingleAsync(item => item.salon_id == scenario.SalonId && item.service_id == scenario.FirstServiceId));
        updatedStaffService.duration_minutes.ShouldBe(40);
        updatedStaffService.price_amount.ShouldBe(120);
    }
}