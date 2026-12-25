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
    .WithAspNetCoreEnvironment();

// Aspire injects referenced connection strings and service URLs directly into each
// process; no intermediate .env file is needed. Optional credentials come from
// AppHost user-secrets or the AppHost process environment, never checked-in settings.
var telegramBotToken = builder.Configuration["Telegram:BotToken"];
if (!string.IsNullOrWhiteSpace(telegramBotToken))
{
    web.WithEnvironment("Telegram__BotToken", telegramBotToken);
}

var telegramWebhookSecret = builder.Configuration["Telegram:WebhookSecret"];
if (!string.IsNullOrWhiteSpace(telegramWebhookSecret))
{
    web.WithEnvironment("Telegram__WebhookSecret", telegramWebhookSecret);
}

if (builder.ExecutionContext.IsRunMode)
{
    var redis = builder.AddRedis(Services.Redis);
    web.WithReference(redis).WaitFor(redis);
}

var gateway = builder.AddProject<Projects.Gateway>(Services.ApiGateway)
    .WithReference(web)
    .WaitFor(web)
    .WithExternalHttpEndpoints()
    .WithAspNetCoreEnvironment()
    .WithUrlForEndpoint("http", url =>
    {
        url.DisplayText = "Scalar API Reference";
        url.Url = "/scalar";
    });

builder.AddJavaScriptApp(Services.WebFrontend, "../../../frontend", "dev")
    .WithHttpEndpoint(env: "PORT")
    .WithReference(gateway)
    .WithEnvironment("BACKEND_API_URL", gateway.GetEndpoint("http"))
    .WaitFor(gateway)
    .WithExternalHttpEndpoints();

builder.Build().Run();
