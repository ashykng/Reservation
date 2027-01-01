using System.Net;
using System.Net.Http.Json;
using backend.Application.ReferenceData;
using backend.Domain.Entities;
using backend.Infrastructure.Data;
using Microsoft.Extensions.DependencyInjection;

namespace backend.Application.FunctionalTests.ReferenceData;

public sealed class ReferenceDataTests : TestBase
{
    [Test]
    public async Task ReferenceDataCanBeManagedAndCitiesCanBeFilteredByProvince()
    {
        _ = await TestApp.SendAsync(new GetProvincesQuery());
        var provinceId = await TestApp.SendAsync(new CreateProvinceCommand("ir-01", "Province One"));
        _ = await TestApp.SendAsync(new GetCitiesQuery());
        _ = await TestApp.SendAsync(new GetCitiesQuery(provinceId));
        var cityId = await TestApp.SendAsync(new CreateCityCommand(provinceId, "city-01", "City One"));
        await TestApp.SendAsync(new CreateCityCommand(provinceId, "city-02", "City Two"));

        (await TestApp.SendAsync(new GetProvincesQuery())).ShouldContain(province => province.Id == provinceId);
        var filteredCities = await TestApp.SendAsync(new GetCitiesQuery(provinceId));
        filteredCities.Count.ShouldBe(2);
        filteredCities.ShouldAllBe(city => city.ProvinceId == provinceId);
        filteredCities.ShouldContain(city => city.Id == cityId && city.ProvinceName == "Province One");
        (await TestApp.SendAsync(new GetCitiesQuery())).Count.ShouldBeGreaterThanOrEqualTo(2);

        using var client = FunctionalTestSetup.CreateClient();
        var response = await client.GetAsync($"/api/city/findallFilterByprovince/{provinceId}");
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var citiesFromApi = await response.Content.ReadFromJsonAsync<List<CityDto>>();
        citiesFromApi.ShouldNotBeNull();
        citiesFromApi.Count.ShouldBe(2);

        _ = await TestApp.SendAsync(new GetCatStatusesQuery());
        var categoryCode = $"custom-{Guid.NewGuid():N}";
        var categoryId = await TestApp.SendAsync(new CreateCatStatusCommand(categoryCode, "Custom state"));
        (await TestApp.SendAsync(new GetCatStatusesQuery())).ShouldContain(category => category.Id == categoryId);
        (await TestApp.SendAsync(new GetCatStatusQuery(categoryId)))!.Name.ShouldBe("Custom state");
        _ = await TestApp.SendAsync(new GetBaseInfosQuery(categoryId));
        var valueId = await TestApp.SendAsync(new CreateBaseInfoCommand(categoryId, "ready", "Ready", 3));
        var values = await TestApp.SendAsync(new GetBaseInfosQuery(categoryId));
        values.ShouldContain(value => value.Id == valueId && value.CatStatusCode == categoryCode);
        (await TestApp.SendAsync(new GetBaseInfoQuery(valueId)))!.Name.ShouldBe("Ready");
        _ = await TestApp.SendAsync(new GetProvinceQuery(provinceId));
        _ = await TestApp.SendAsync(new GetCityQuery(cityId));

        (await TestApp.SendAsync(new UpdateCityCommand(cityId, provinceId, "CITY-01", "Renamed city", true))).ShouldBeTrue();
        (await TestApp.SendAsync(new UpdateBaseInfoCommand(valueId, categoryId, "ready", "Available", 1, true))).ShouldBeTrue();
        var updatedCategoryCode = $"{categoryCode}-updated";
        (await TestApp.SendAsync(new UpdateCatStatusCommand(categoryId, updatedCategoryCode, "Updated state", true))).ShouldBeTrue();
        (await TestApp.SendAsync(new UpdateProvinceCommand(provinceId, "IR-01", "Updated province", true))).ShouldBeTrue();

        (await TestApp.SendAsync(new GetCityQuery(cityId)))!.Name.ShouldBe("Renamed city");
        (await TestApp.SendAsync(new GetCitiesQuery(provinceId))).Single(city => city.Id == cityId).ProvinceName.ShouldBe("Updated province");
        (await TestApp.SendAsync(new GetBaseInfoQuery(valueId)))!.Name.ShouldBe("Available");
        (await TestApp.SendAsync(new GetBaseInfosQuery(categoryId))).Single().CatStatusCode.ShouldBe(updatedCategoryCode);
        (await TestApp.SendAsync(new GetCatStatusQuery(categoryId)))!.Name.ShouldBe("Updated state");
        (await TestApp.SendAsync(new GetProvinceQuery(provinceId)))!.Name.ShouldBe("Updated province");

        (await TestApp.SendAsync(new DeleteCityCommand(cityId))).ShouldBeTrue();
        (await TestApp.SendAsync(new GetCityQuery(cityId))).ShouldBeNull();
        (await TestApp.SendAsync(new GetCitiesQuery(provinceId))).Count.ShouldBe(1);
        (await TestApp.SendAsync(new DeleteCityCommand(filteredCities.Single(city => city.Id != cityId).Id))).ShouldBeTrue();
        (await TestApp.SendAsync(new GetCitiesQuery(provinceId))).ShouldBeEmpty();
        (await TestApp.SendAsync(new DeleteProvinceCommand(provinceId))).ShouldBeTrue();
        (await TestApp.SendAsync(new GetProvinceQuery(provinceId))).ShouldBeNull();
        (await TestApp.SendAsync(new DeleteBaseInfoCommand(valueId))).ShouldBeTrue();
        (await TestApp.SendAsync(new GetBaseInfoQuery(valueId))).ShouldBeNull();
        (await TestApp.SendAsync(new DeleteCatStatusCommand(categoryId))).ShouldBeTrue();
        (await TestApp.SendAsync(new GetCatStatusQuery(categoryId))).ShouldBeNull();
    }

    [Test]
    public async Task BookingStatusesAreSeededAndCannotBeDeletedOrReassigned()
    {
        var bookingStatuses = await TestApp.SendAsync(new GetBaseInfosQuery(BookingStatusLookup.CategoryId));

        bookingStatuses.Select(status => status.Code).ShouldBe([
            nameof(BookingStatus.Confirmed),
            nameof(BookingStatus.Cancelled),
            nameof(BookingStatus.Expired)
        ]);
        await Should.ThrowAsync<backend.Application.Common.Exceptions.ValidationException>(
            () => TestApp.SendAsync(new DeleteBaseInfoCommand(BookingStatusLookup.ConfirmedId)));
    }

    [Test]
    public async Task WeekdaysAndIranLocationsAreSeededIdempotently()
    {
        var categories = await TestApp.SendAsync(new GetCatStatusesQuery());
        var weekdayCategory = categories.Single(category => category.Code == "weekday");
        var weekdays = await TestApp.SendAsync(new GetBaseInfosQuery(weekdayCategory.Id));

        weekdays.Select(day => day.Code).ShouldBe(["6", "0", "1", "2", "3", "4", "5"]);
        weekdays.Select(day => day.Name).ShouldBe(["شنبه", "یکشنبه", "دوشنبه", "سه‌شنبه", "چهارشنبه", "پنجشنبه", "جمعه"]);

        var provinces = await TestApp.SendAsync(new GetProvincesQuery());
        provinces.Count.ShouldBe(31);
        var tehran = provinces.Single(province => province.Code == "123");
        tehran.Name.ShouldBe("تهران");

        var cities = await TestApp.SendAsync(new GetCitiesQuery());
        cities.Count.ShouldBe(1481);
        cities.ShouldContain(city => city.ProvinceId == tehran.Id && city.Name == "تهران");
        (await TestApp.SendAsync(new GetCitiesQuery(tehran.Id))).Count.ShouldBe(55);

        using (var scope = FunctionalTestSetup.ScopeFactory.CreateScope())
        {
            var initialiser = scope.ServiceProvider.GetRequiredService<ApplicationDbContextInitialiser>();
            await initialiser.TrySeedAsync();
        }

        (await TestApp.SendAsync(new GetProvincesQuery())).Count.ShouldBe(31);
        (await TestApp.SendAsync(new GetCitiesQuery())).Count.ShouldBe(1481);
        (await TestApp.SendAsync(new GetBaseInfosQuery(weekdayCategory.Id))).Count.ShouldBe(7);
    }
}