using backend.Shared;

var builder = DistributedApplication.CreateBuilder(args);

builder.AddAzureContainerAppEnvironment("aca-env");

var databaseServer = builder
    .AddAzurePostgresFlexibleServer(Services.DatabaseServer)
    .WithPasswordAuthentication()
    .RunAsContainer(container => 
        container.WithLifetime(ContainerLifetime.Persistent))
    .AddDatabase(Services.Database);

var web = builder.AddProject<Projects.Web>(Services.WebApi)
    .WithReference(databaseServer)
    .WaitFor(databaseServer)
    .WithExternalHttpEndpoints()
    .WithAspNetCoreEnvironment()
    .WithUrlForEndpoint("http", url =>
    {
        url.DisplayText = "Scalar API Reference";
        url.Url = "/scalar";
    });

if (builder.ExecutionContext.IsRunMode)
{
    var redis = builder.AddRedis(Services.Redis);
    web.WithReference(redis).WaitFor(redis);
}

builder.AddJavaScriptApp(Services.WebFrontend, "../../../frontend", "dev")
    .WithHttpEndpoint(env: "PORT")
    .WithReference(web)
    .WithEnvironment("BACKEND_API_URL", web.GetEndpoint("http"))
    .WaitFor(web)
    .WithExternalHttpEndpoints();

builder.Build().Run();
