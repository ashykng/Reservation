using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using backend.Application.FunctionalTests.Infrastructure;

namespace backend.Application.FunctionalTests.Identity;

public sealed class IdentitySalonCreationTests : TestBase
{
    [Test]
    public async Task OwnerCanAddStaffAndStaffCanSaveAndReloadTheirSchedule()
    {
        using var client = FunctionalTestSetup.CreateClient();
        var email = $"salon-owner-{Guid.NewGuid():N}@example.test";
        const string password = "Test-only-Password123!";

        using var registerResponse = await client.PostAsJsonAsync("/api/identity/register", new
        {
            email,
            password
        });
        registerResponse.IsSuccessStatusCode.ShouldBeTrue();

        using var loginResponse = await client.PostAsJsonAsync("/api/identity/login?useCookies=false", new
        {
            email,
            password
        });
        loginResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        var token = await loginResponse.Content.ReadFromJsonAsync<IdentityTokenResponse>();
        token.ShouldNotBeNull();
        token.AccessToken.ShouldNotBeNullOrWhiteSpace();

        using var identityRequest = new HttpRequestMessage(HttpMethod.Get, "/api/identity/manage/info");
        identityRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token.AccessToken);
        using var identityResponse = await client.SendAsync(identityRequest);
        identityResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

        var salonPayload = new
        {
            name = "Authentication Test Salon",
            slug = $"authentication-test-{Guid.NewGuid():N}",
            timezone = "UTC",
            currency = "IRR",
            allowOnlineBooking = true,
            depositValue = 0,
            minAdvanceMinutes = 0,
            maxAdvanceDays = 30,
            cancellationCutoffMinutes = 0,
            allowCustomerCancellation = true,
            businessHours = new[]
            {
                new { weekday = 1, opensAt = "09:00:00", closesAt = "18:00:00" }
            }
        };
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/salons")
        {
            Content = JsonContent.Create(salonPayload)
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token.AccessToken);

        using var response = await client.SendAsync(request);

        var responseBody = await response.Content.ReadAsStringAsync();
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created),
            $"Expected salon creation to succeed, received {(int)response.StatusCode}: {responseBody}; challenge: {string.Join(", ", response.Headers.WwwAuthenticate)}");
        using var salonDocument = JsonDocument.Parse(responseBody);
        var salonId = salonDocument.RootElement.GetProperty("salon").GetProperty("id").GetString();
        salonId.ShouldNotBeNullOrWhiteSpace();

        using var duplicateRequest = new HttpRequestMessage(HttpMethod.Post, "/api/salons")
        {
            Content = JsonContent.Create(salonPayload)
        };
        duplicateRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token.AccessToken);
        using var duplicateResponse = await client.SendAsync(duplicateRequest);
        duplicateResponse.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        using var validationDocument = JsonDocument.Parse(await duplicateResponse.Content.ReadAsStringAsync());
        validationDocument.RootElement.GetProperty("errors").GetProperty("Slug")[0].GetString()
            .ShouldBe("This salon slug is already in use.");

        var staffEmail = $"salon-staff-{Guid.NewGuid():N}@example.test";
        using var staffRegisterResponse = await client.PostAsJsonAsync("/api/identity/register", new
        {
            email = staffEmail,
            password
        });
        staffRegisterResponse.IsSuccessStatusCode.ShouldBeTrue();

        using var staffLoginResponse = await client.PostAsJsonAsync("/api/identity/login?useCookies=false", new
        {
            email = staffEmail,
            password
        });
        staffLoginResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        var staffToken = await staffLoginResponse.Content.ReadFromJsonAsync<IdentityTokenResponse>();
        staffToken.ShouldNotBeNull();
        staffToken.AccessToken.ShouldNotBeNullOrWhiteSpace();

        using var addStaffRequest = new HttpRequestMessage(HttpMethod.Post, $"/api/salons/{salonId}/staff")
        {
            Content = JsonContent.Create(new
            {
                email = staffEmail,
                fullName = "Functional Test Staff",
                phone = (string?)null,
                positionName = "Stylist",
                positionDescription = (string?)null,
                canManage = false,
                publicName = "Test Stylist",
                biography = (string?)null,
                displayColor = (string?)null,
                isBookable = true,
                acceptsOnline = true,
                workingHours = new[]
                {
                    new { weekday = 1, startsAt = "09:00:00", endsAt = "18:00:00" }
                }
            })
        };
        addStaffRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token.AccessToken);

        using var addStaffResponse = await client.SendAsync(addStaffRequest);

        addStaffResponse.StatusCode.ShouldBe(HttpStatusCode.Created);
        using var membershipDocument = JsonDocument.Parse(await addStaffResponse.Content.ReadAsStringAsync());
        var membershipId = membershipDocument.RootElement.GetProperty("membershipId").GetString();
        membershipId.ShouldNotBeNullOrWhiteSpace();

        using var serviceRequest = new HttpRequestMessage(HttpMethod.Post, $"/api/salons/{salonId}/services")
        {
            Content = JsonContent.Create(new
            {
                name = "Functional Test Service",
                description = (string?)null,
                categoryName = "Hair",
                defaultDurationMinutes = 60,
                defaultPriceAmount = 100,
                depositValue = (decimal?)null,
                staffServices = new[]
                {
                    new
                    {
                        staffMembershipId = membershipId,
                        durationMinutes = 45,
                        priceAmount = 125,
                        bufferBeforeMinutes = 5,
                        bufferAfterMinutes = 10
                    }
                }
            })
        };
        serviceRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token.AccessToken);
        using var serviceResponse = await client.SendAsync(serviceRequest);
        serviceResponse.StatusCode.ShouldBe(HttpStatusCode.Created);
        using var serviceDocument = JsonDocument.Parse(await serviceResponse.Content.ReadAsStringAsync());
        var serviceId = serviceDocument.RootElement.GetProperty("serviceId").GetString();
        serviceId.ShouldNotBeNullOrWhiteSpace();

        using var saveScheduleRequest = new HttpRequestMessage(HttpMethod.Put, $"/api/salons/{salonId}/staff/me/schedule")
        {
            Content = JsonContent.Create(new
            {
                isBookable = true,
                acceptsOnline = true,
                workingHours = new[]
                {
                    new { weekday = 1, startsAt = "10:00:00", endsAt = "17:00:00" }
                },
                offerings = new[]
                {
                    new
                    {
                        serviceId,
                        durationMinutes = 45,
                        priceAmount = 125,
                        bufferBeforeMinutes = 5,
                        bufferAfterMinutes = 10
                    }
                }
            })
        };
        saveScheduleRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", staffToken.AccessToken);
        using var saveScheduleResponse = await client.SendAsync(saveScheduleRequest);
        saveScheduleResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

        using var getScheduleRequest = new HttpRequestMessage(HttpMethod.Get, $"/api/salons/{salonId}/staff/me/schedule");
        getScheduleRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", staffToken.AccessToken);
        using var getScheduleResponse = await client.SendAsync(getScheduleRequest);
        getScheduleResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var scheduleDocument = JsonDocument.Parse(await getScheduleResponse.Content.ReadAsStringAsync());
        var schedule = scheduleDocument.RootElement;
        schedule.GetProperty("isBookable").GetBoolean().ShouldBeTrue();
        schedule.GetProperty("acceptsOnline").GetBoolean().ShouldBeTrue();
        schedule.GetProperty("workingHours")[0].GetProperty("startsAt").GetString().ShouldBe("10:00:00");
        schedule.GetProperty("offerings")[0].GetProperty("serviceId").GetString().ShouldBe(serviceId);
        schedule.GetProperty("offerings")[0].GetProperty("durationMinutes").GetInt32().ShouldBe(45);
        schedule.GetProperty("offerings")[0].GetProperty("priceAmount").GetDecimal().ShouldBe(125);
        schedule.GetProperty("offerings")[0].GetProperty("bufferBeforeMinutes").GetInt32().ShouldBe(5);
        schedule.GetProperty("offerings")[0].GetProperty("bufferAfterMinutes").GetInt32().ShouldBe(10);
    }

    private sealed record IdentityTokenResponse(string AccessToken, string RefreshToken, int ExpiresIn, string TokenType);
}
