using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using backend.Application.FunctionalTests.Infrastructure;

namespace backend.Application.FunctionalTests.Identity;

public sealed class IdentitySalonCreationTests : TestBase
{
    [Test]
    public async Task RegisteredOwnerCanCreateSalonAndAddAnotherRegisteredUserAsStaff()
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

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/salons")
        {
            Content = JsonContent.Create(new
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
            })
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token.AccessToken);

        using var response = await client.SendAsync(request);

        var responseBody = await response.Content.ReadAsStringAsync();
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created),
            $"Expected salon creation to succeed, received {(int)response.StatusCode}: {responseBody}; challenge: {string.Join(", ", response.Headers.WwwAuthenticate)}");
        using var salonDocument = JsonDocument.Parse(responseBody);
        var salonId = salonDocument.RootElement.GetProperty("salon").GetProperty("id").GetString();
        salonId.ShouldNotBeNullOrWhiteSpace();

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
    }

    private sealed record IdentityTokenResponse(string AccessToken, string RefreshToken, int ExpiresIn, string TokenType);
}