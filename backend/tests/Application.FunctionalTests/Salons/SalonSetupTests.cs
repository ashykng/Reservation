using System.Net;
using System.Net.Http.Json;
using backend.Application.Common.Exceptions;
using backend.Application.Salons;
using backend.Application.Salons.Commands.CreateSalonService;
using backend.Application.Salons.Commands.UpdateSalonSetup;
using backend.Application.Salons.Queries.GetSalonServiceCatalog;
using backend.Application.Salons.Queries.GetSalonSetup;
using backend.Application.Salons.Queries.GetPublicSalonCatalog;
using backend.Application.Salons.Queries.GetPublicSalons;
using Microsoft.EntityFrameworkCore;

namespace backend.Application.FunctionalTests.Salons;

public sealed class SalonSetupTests : TestBase
{
    [Test]
    public async Task CustomersCanDiscoverOnlineSalonsAndBookableServiceOptions()
    {
        var scenario = await SalonScenarioBuilder.CreateAsync();
        await TestApp.RunAsUserAsync("customer@local", "Customer1234!", []);

        var results = await TestApp.SendAsync(new GetPublicSalonsQuery("beauty", "Test City"));
        results.TotalCount.ShouldBe(1);
        results.Salons.ShouldHaveSingleItem();
        results.Salons[0].Id.ShouldBe(scenario.SalonId);
        results.Salons[0].Currency.ShouldBe("USD");

        var catalog = await TestApp.SendAsync(new GetPublicSalonCatalogQuery(scenario.SalonId));
        catalog.ShouldNotBeNull();
        catalog.Salon.Id.ShouldBe(scenario.SalonId);
        catalog.Services.Count.ShouldBe(2);
        var service = catalog.Services.Single(item => item.Id == scenario.FirstServiceId);
        service.StaffOptions.ShouldHaveSingleItem();
        service.StaffOptions[0].StaffMembershipId.ShouldBe(scenario.StaffMembershipId);
        service.StaffOptions[0].StaffName.ShouldBe("Mina");
        service.StaffOptions[0].DurationMinutes.ShouldBe(30);
        service.StaffOptions[0].PriceAmount.ShouldBe(100);

        using var client = FunctionalTestSetup.CreateClient();
        var response = await client.GetAsync("/api/salons?searchTerm=beauty&city=Test%20City");
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var publicResults = await response.Content.ReadFromJsonAsync<PublicSalonSearchResult>();
        publicResults.ShouldNotBeNull();
        publicResults.TotalCount.ShouldBe(1);

        var catalogResponse = await client.GetAsync($"/api/salons/{scenario.SalonId}/catalog");
        catalogResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        var publicCatalog = await catalogResponse.Content.ReadFromJsonAsync<PublicSalonCatalogResponse>();
        publicCatalog.ShouldNotBeNull();
        publicCatalog.Services.Count.ShouldBe(2);
    }

    [Test]
    public async Task PublicDiscoveryHidesInactiveOffersAndSalonsUnavailableForOnlineBooking()
    {
        var scenario = await SalonScenarioBuilder.CreateAsync();
        await TestApp.ExecuteDbContextAsync(async context =>
        {
            var service = await context.services.SingleAsync(item => item.id == scenario.FirstServiceId);
            service.is_active = false;
        });

        var catalog = await TestApp.SendAsync(new GetPublicSalonCatalogQuery(scenario.SalonId));
        catalog.ShouldNotBeNull();
        catalog.Services.Count.ShouldBe(1);
        catalog.Services.ShouldNotContain(item => item.Id == scenario.FirstServiceId);

        await TestApp.ExecuteDbContextAsync(async context =>
        {
            var settings = await context.salon_booking_settings.SingleAsync(item => item.salon_id == scenario.SalonId);
            settings.allow_online_booking = false;
        });

        var results = await TestApp.SendAsync(new GetPublicSalonsQuery());
        results.TotalCount.ShouldBe(0);
        (await TestApp.SendAsync(new GetPublicSalonCatalogQuery(scenario.SalonId))).ShouldBeNull();
    }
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