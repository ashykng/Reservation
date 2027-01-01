using System.Security.Cryptography;
using System.Text;
using backend.Web.Services;

namespace backend.Web.Endpoints;

public sealed class TelegramEndpoints : IEndpointGroup
{
    public static string? RoutePrefix => "/api/telegram";

    public static void Map(RouteGroupBuilder groupBuilder)
    {
        groupBuilder.MapPost(ReceiveUpdate, "webhook");
    }

    public static async Task<IResult> ReceiveUpdate(
        HttpRequest request,
        TelegramUpdate update,
        TelegramBookingBot bot,
        IConfiguration configuration,
        CancellationToken cancellationToken)
    {
        if (!bot.IsConfigured)
        {
            return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        var expectedSecret = configuration["Telegram:WebhookSecret"]?.Trim();
        if (!string.IsNullOrWhiteSpace(expectedSecret))
        {
            var suppliedSecret = request.Headers["X-Telegram-Bot-Api-Secret-Token"].ToString();
            if (!FixedTimeEquals(expectedSecret, suppliedSecret))
            {
                return Results.Unauthorized();
            }
        }

        await bot.HandleAsync(update, cancellationToken);
        return Results.Ok();
    }

    private static bool FixedTimeEquals(string expected, string supplied)
    {
        var expectedBytes = Encoding.UTF8.GetBytes(expected);
        var suppliedBytes = Encoding.UTF8.GetBytes(supplied);
        return expectedBytes.Length == suppliedBytes.Length &&
               CryptographicOperations.FixedTimeEquals(expectedBytes, suppliedBytes);
    }
}
