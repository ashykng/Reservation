using backend.Application.Common.Interfaces;
using backend.Shared;
using backend.Web.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace backend.Application.FunctionalTests.Infrastructure;

public class WebApiFactory(string connectionString, string redisConnectionString) : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder
            .UseSetting($"ConnectionStrings:{backend.Shared.Services.Database}", connectionString);
        builder.UseSetting($"ConnectionStrings:{backend.Shared.Services.Redis}", redisConnectionString);

        builder.ConfigureTestServices(services =>
        {
            services
                .RemoveAll<IUser>()
                .AddScoped<IUser>(provider =>
                {
                    var httpContextAccessor = provider.GetRequiredService<IHttpContextAccessor>();
                    if (httpContextAccessor.HttpContext?.User.Identity?.IsAuthenticated == true)
                    {
                        return new CurrentUser(httpContextAccessor);
                    }

                    var mock = new Mock<IUser>();
                    mock.SetupGet(x => x.Roles).Returns(TestApp.GetRoles());
                    mock.SetupGet(x => x.Id).Returns(TestApp.GetUserId());
                    return mock.Object;
                });
        });
    }
}
