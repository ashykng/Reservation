using System.Text.Json;
using backend.Application.FunctionalTests.Infrastructure;

namespace backend.Application.FunctionalTests.Identity;

public sealed class OpenApiAuthenticationTests : TestBase
{
    [Test]
    public async Task OpenApiAdvertisesBearerAuthenticationOnlyForProtectedOperations()
    {
        using var client = FunctionalTestSetup.CreateClient();
        using var response = await client.GetAsync("/openapi/v1.json");
        response.EnsureSuccessStatusCode();

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = document.RootElement;
        var bearerScheme = root
            .GetProperty("components")
            .GetProperty("securitySchemes")
            .GetProperty("Bearer");

        bearerScheme.GetProperty("type").GetString().ShouldBe("http");
        bearerScheme.GetProperty("scheme").GetString().ShouldBe("bearer");

        var protectedOperation = root
            .GetProperty("paths")
            .GetProperty("/api/bookings/{bookingId}/payments")
            .GetProperty("get");
        var securityRequirements = protectedOperation.GetProperty("security");
        securityRequirements[0].TryGetProperty("Bearer", out _).ShouldBeTrue();

        var publicOperation = root
            .GetProperty("paths")
            .GetProperty("/api/salons")
            .GetProperty("get");
        publicOperation.TryGetProperty("security", out _).ShouldBeFalse();
    }
}