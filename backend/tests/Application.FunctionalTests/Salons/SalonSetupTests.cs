using backend.Application.Common.Exceptions;
using backend.Application.Salons;
using backend.Application.Salons.Commands.CreateSalonService;
using backend.Application.Salons.Commands.UpdateSalonSetup;
using backend.Application.Salons.Queries.GetSalonServiceCatalog;
using backend.Application.Salons.Queries.GetSalonSetup;

namespace backend.Application.FunctionalTests.Salons;

public sealed class SalonSetupTests : TestBase
{
    [Test]
    public async Task OwnerCanReadAndUpdateSalonSetupWhileStaffCanReadTheCatalogOnly()
    {
        var scenario = await SalonScenarioBuilder.CreateAsync();
        var setup = await TestApp.SendAsync(new GetSalonSetupQuery(scenario.SalonId));

        setup.ShouldNotBeNull();
        setup.Salon.Name.ShouldBe("Test Beauty Salon");
        setup.BookingSettings.Currency.ShouldBe("USD");
        setup.BusinessHours.Count.ShouldBe(7);
        setup.Staff.Count.ShouldBe(1);
        setup.Staff[0].MembershipId.ShouldBe(scenario.StaffMembershipId);
        setup.Staff[0].IsBookable.ShouldBeTrue();
        setup.Services.Select(service => service.Id).ShouldBe([scenario.FirstServiceId, scenario.SecondServiceId]);

        var updated = await TestApp.SendAsync(new UpdateSalonSetupCommand(
            scenario.SalonId,
            "Updated Beauty Salon",
            "updated-beauty-salon",
            "UTC",
            "CAD",
            null,
            null,
            "ca",
            "Toronto",
            null,
            null,
            true,
            true,
            5,
            10,
            30,
            0,
            true,
            setup.BusinessHours));

        updated.Salon.Name.ShouldBe("Updated Beauty Salon");
        updated.Salon.CountryCode.ShouldBe("CA");
        updated.BookingSettings.Currency.ShouldBe("CAD");

        TestApp.SetCurrentUser(scenario.StaffIdentityId);
        var catalog = await TestApp.SendAsync(new GetSalonServiceCatalogQuery(scenario.SalonId));
        catalog.Count.ShouldBe(2);
        catalog.Select(service => service.Id).ShouldBe([scenario.FirstServiceId, scenario.SecondServiceId]);

        await Should.ThrowAsync<ForbiddenAccessException>(
            () => TestApp.SendAsync(new GetSalonSetupQuery(scenario.SalonId)));
        await Should.ThrowAsync<ForbiddenAccessException>(() => TestApp.SendAsync(new CreateSalonServiceCommand(
            scenario.SalonId,
            "Unauthorized service",
            null,
            null,
            30,
            50,
            null,
            [new(scenario.StaffMembershipId, 30, 50)])));
    }
}