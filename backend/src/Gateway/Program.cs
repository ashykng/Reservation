using Serilog;
using Yarp.ReverseProxy.Forwarder;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.Logging.AddSerilog(new LoggerConfiguration()
    .MinimumLevel.Error()
    .WriteTo.File(
        Path.Combine(builder.Environment.ContentRootPath, "logs", "gateway-.log"),
        rollingInterval: RollingInterval.Day,
        retainedFileCountLimit: 30,
        shared: true,
        outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {SourceContext}: {Message:lj}{NewLine}{Exception}")
    .CreateLogger(), dispose: true);

builder.Services.AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"))
    .AddServiceDiscoveryDestinationResolver();

var app = builder.Build();

app.Use(async (context, next) =>
{
    try
    {
        await next(context);

        if (context.Response.StatusCode >= StatusCodes.Status500InternalServerError)
        {
            var forwarderError = context.Features.Get<IForwarderErrorFeature>();
            if (forwarderError is not null)
            {
                app.Logger.LogError(
                    forwarderError.Exception,
                    "Gateway proxy failed with {ForwarderError} and status code {StatusCode} for {Method} {Path}. TraceId: {TraceId}",
                    forwarderError.Error,
                    context.Response.StatusCode,
                    context.Request.Method,
                    context.Request.Path,
                    context.TraceIdentifier);
            }
            else
            {
                app.Logger.LogError(
                    "Gateway request failed with status code {StatusCode} for {Method} {Path}. TraceId: {TraceId}",
                    context.Response.StatusCode,
                    context.Request.Method,
                    context.Request.Path,
                    context.TraceIdentifier);
            }
        }
    }
    catch (Exception exception)
    {
        app.Logger.LogError(
            exception,
            "Unhandled gateway exception for {Method} {Path}. TraceId: {TraceId}",
            context.Request.Method,
            context.Request.Path,
            context.TraceIdentifier);
        throw;
    }
});

app.MapDefaultEndpoints();
app.MapReverseProxy();

app.Run();