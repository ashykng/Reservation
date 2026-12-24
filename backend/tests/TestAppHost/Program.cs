using backend.Shared;

namespace backend.TestAppHost;

public class Program
{
    public static void Main(string[] args)
    {
        var builder = DistributedApplication.CreateBuilder(args);

        builder.AddPostgres(Services.DatabaseServer)
            .AddDatabase(Services.Database);

        builder.AddRedis(Services.Redis);

        builder.Build().Run();
    }
}