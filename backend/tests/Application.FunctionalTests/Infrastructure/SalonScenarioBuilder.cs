using backend.Application.Salons;
using backend.Application.Salons.Commands.AddSalonStaff;
using backend.Application.Salons.Commands.CreateSalon;
using backend.Application.Salons.Commands.CreateSalonService;
using backend.Application.Salons.Commands.SetMySalonSchedule;

namespace backend.Application.FunctionalTests.Infrastructure;

public sealed record SalonScenario(
    Guid SalonId,
    string OwnerIdentityId,
    string StaffIdentityId,
    Guid StaffMembershipId,
    Guid FirstServiceId,
    Guid SecondServiceId);

public static class SalonScenarioBuilder
{
    private const string StaffEmail = "stylist@local";

    public static async Task<SalonScenario> CreateAsync(int minAdvanceMinutes = 10, bool requireDeposit = true)
    {
        var ownerIdentityId = await TestApp.RunAsDefaultUserAsync();
        var hours = Enumerable.Range(0, 7)
            .Select(day => new SalonBusinessHourInput((short)day, new TimeOnly(0, 0), new TimeOnly(23, 59)))
            .ToArray();
        var setup = await TestApp.SendAsync(new CreateSalonCommand(
            "Test Beauty Salon",
            $"test-salon-{Guid.NewGuid():N}",
            "UTC",
            "USD",
            "Salon Owner",
            "+10000000001",
            "owner@salon.test",
            "US",
            "Test City",
            "1 Test Street",
            "10001",
            true,
            requireDeposit ? 5 : 0,
            minAdvanceMinutes,
            30,
            0,
            true,
            hours));

        var salonId = setup.Salon.Id;
        var staffIdentityId = await TestApp.RunAsUserAsync(StaffEmail, "Stylist1234!", []);
        TestApp.SetCurrentUser(ownerIdentityId);

        var staffMembershipId = await TestApp.SendAsync(new AddSalonStaffCommand(
            salonId,
            StaffEmail,
            "Test Stylist",
            "+10000000002",
            "Stylist",
            null,
            false,
            "Mina",
            "Hair stylist",
            "#D45A90",
            true,
            true,
            hours.Select(hour => new StaffWorkingHourInput(hour.Weekday, hour.OpensAt, hour.ClosesAt)).ToArray()));

        var firstServiceId = await TestApp.SendAsync(new CreateSalonServiceCommand(
            salonId,
            "Hair Styling",
            "Wash and styling",
            "Hair",
            30,
            100,
            requireDeposit ? 10 : null,
            [new(staffMembershipId, 30, 100)]));
        var secondServiceId = await TestApp.SendAsync(new CreateSalonServiceCommand(
            salonId,
            "Hair Treatment",
            "Conditioning treatment",
            "Hair",
            20,
            80,
            requireDeposit ? 5 : null,
            [new(staffMembershipId, 20, 80)]));

        TestApp.SetCurrentUser(staffIdentityId);
        await TestApp.SendAsync(new SetMySalonScheduleCommand(
            salonId,
            true,
            true,
            hours.Select(hour => new StaffWorkingHourInput(hour.Weekday, hour.OpensAt, hour.ClosesAt)).ToArray(),
            [new(firstServiceId, 30, 100), new(secondServiceId, 20, 80)]));

        TestApp.SetCurrentUser(ownerIdentityId);
        return new SalonScenario(
            salonId,
            ownerIdentityId,
            staffIdentityId,
            staffMembershipId,
            firstServiceId,
            secondServiceId);
    }
}