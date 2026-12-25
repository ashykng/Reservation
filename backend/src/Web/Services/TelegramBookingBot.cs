using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using backend.Application.Bookings;
using backend.Application.Bookings.Commands.CancelBooking;
using backend.Application.Bookings.Commands.CreateBooking;
using backend.Application.Bookings.Queries.FindBookingAvailability;
using backend.Application.Bookings.Queries.FindBookingForCancellation;
using backend.Application.Common.Interfaces;
using backend.Application.Salons.Queries.GetPublicSalonCatalog;
using backend.Application.Salons.Queries.GetPublicSalons;
using backend.Domain.Entities;
using MediatR;

namespace backend.Web.Services;

public sealed class TelegramBotOptions
{
    public string? BotToken { get; set; }
    public string? WebhookSecret { get; set; }
}

public sealed class TelegramBookingBot(
    IHttpClientFactory httpClientFactory,
    IConfiguration configuration,
    IApplicationDbContext context,
    ISender sender)
{
    private readonly string _botToken = configuration["Telegram:BotToken"]?.Trim() ?? string.Empty;

    public bool IsConfigured => !string.IsNullOrWhiteSpace(_botToken);

    public async Task HandleAsync(TelegramUpdate update, CancellationToken cancellationToken)
    {
        if (!IsConfigured)
        {
            return;
        }

        if (update.CallbackQuery is not null)
        {
            await HandleCallbackAsync(update.CallbackQuery, cancellationToken);
            return;
        }

        var chatId = update.Message?.Chat?.Id;
        var text = update.Message?.Text?.Trim();
        if (chatId is null || string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        if (text.Equals("/start", StringComparison.OrdinalIgnoreCase) ||
            text.Equals("/help", StringComparison.OrdinalIgnoreCase))
        {
            await ResetSessionAsync(chatId.Value, cancellationToken);
            await SendMenuAsync(chatId.Value, cancellationToken);
            return;
        }

        if (text.Equals("/book", StringComparison.OrdinalIgnoreCase))
        {
            await ShowSalonsAsync(chatId.Value, cancellationToken);
            return;
        }

        if (text.Equals("/cancel", StringComparison.OrdinalIgnoreCase))
        {
            var session = await GetSessionAsync(chatId.Value, cancellationToken);
            session.state = "AwaitCancelCode";
            session.booking_code = null;
            session.customer_phone = null;
            await context.SaveChangesAsync(cancellationToken);
            await SendTextAsync(chatId.Value, "کد رزرو را ارسال کنید:", cancellationToken);
            return;
        }

        var activeSession = await GetSessionAsync(chatId.Value, cancellationToken);
        switch (activeSession.state)
        {
            case "AwaitName":
                activeSession.customer_name = text[..Math.Min(text.Length, 160)].Trim();
                activeSession.state = "AwaitPhone";
                await context.SaveChangesAsync(cancellationToken);
                await SendTextAsync(chatId.Value, "شماره موبایل خود را وارد کنید:", cancellationToken);
                break;

            case "AwaitPhone":
                activeSession.customer_phone = text[..Math.Min(text.Length, 32)].Trim();
                activeSession.state = "AwaitConfirm";
                await context.SaveChangesAsync(cancellationToken);
                await ShowConfirmationAsync(chatId.Value, activeSession, cancellationToken);
                break;

            case "AwaitCancelCode":
                activeSession.booking_code = text[..Math.Min(text.Length, 32)].Trim().ToUpperInvariant();
                activeSession.state = "AwaitCancelPhone";
                await context.SaveChangesAsync(cancellationToken);
                await SendTextAsync(chatId.Value, "شماره موبایلی که با آن رزرو ثبت شده را وارد کنید:", cancellationToken);
                break;

            case "AwaitCancelPhone":
                await CancelByCodeAsync(chatId.Value, activeSession, text, cancellationToken);
                break;

            default:
                await SendMenuAsync(chatId.Value, cancellationToken);
                break;
        }
    }

    private async Task HandleCallbackAsync(TelegramCallbackQuery callback, CancellationToken cancellationToken)
    {
        var chatId = callback.Message?.Chat?.Id;
        if (chatId is null || string.IsNullOrWhiteSpace(callback.Data))
        {
            return;
        }

        var parts = callback.Data.Split(':', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length >= 2 && parts[0] == "salon" && Guid.TryParse(parts[1], out var salonId))
        {
            await ShowCatalogAsync(chatId.Value, salonId, cancellationToken);
        }
        else if (parts.Length >= 3 && parts[0] == "service" &&
                 Guid.TryParse(parts[1], out var serviceId) &&
                 Guid.TryParse(parts[2], out var staffId))
        {
            await StartAvailabilityAsync(chatId.Value, serviceId, staffId, cancellationToken);
        }
        else if (callback.Data == "confirm")
        {
            await ConfirmBookingAsync(chatId.Value, cancellationToken);
        }
        else if (callback.Data == "book")
        {
            await ShowSalonsAsync(chatId.Value, cancellationToken);
        }
        else if (callback.Data == "cancel")
        {
            var session = await GetSessionAsync(chatId.Value, cancellationToken);
            session.state = "AwaitCancelCode";
            await context.SaveChangesAsync(cancellationToken);
            await SendTextAsync(chatId.Value, "کد رزرو را ارسال کنید:", cancellationToken);
        }

        await AnswerCallbackAsync(callback.Id, cancellationToken);
    }

    private async Task ShowSalonsAsync(long chatId, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetPublicSalonsQuery(PageSize: 50), cancellationToken);
        var buttons = result.Salons.Select(salon => new object[]
        {
            new { text = salon.Name, callback_data = $"salon:{salon.Id}" }
        }).ToArray();

        if (buttons.Length == 0)
        {
            await SendTextAsync(chatId, "سالن رزرو آنلاینی یافت نشد.", cancellationToken);
            return;
        }

        await SendTextAsync(chatId, "سالن مورد نظر را انتخاب کنید:", cancellationToken, buttons);
    }

    private async Task ShowCatalogAsync(long chatId, Guid salonId, CancellationToken cancellationToken)
    {
        var catalog = await sender.Send(new GetPublicSalonCatalogQuery(salonId), cancellationToken);
        if (catalog is null)
        {
            await SendTextAsync(chatId, "این سالن در دسترس نیست.", cancellationToken);
            return;
        }

        var session = await GetSessionAsync(chatId, cancellationToken);
        session.salon_id = salonId;
        session.state = "ChooseService";
        await context.SaveChangesAsync(cancellationToken);

        var buttons = catalog.Services.SelectMany(service =>
            service.StaffOptions.Select(option => new object[]
            {
                new
                {
                    text = $"{service.Name} — {option.StaffName} — {option.PriceAmount:N0} {catalog.Salon.Currency}",
                    callback_data = $"service:{service.Id}:{option.StaffMembershipId}"
                }
            })).ToArray();

        if (buttons.Length == 0)
        {
            await SendTextAsync(chatId, "خدمت رزروشدنی برای این سالن پیدا نشد.", cancellationToken);
            return;
        }

        await SendTextAsync(chatId, $"خدمت و کارمند را برای {catalog.Salon.Name} انتخاب کنید:", cancellationToken, buttons);
    }

    private async Task StartAvailabilityAsync(long chatId, Guid serviceId, Guid staffId, CancellationToken cancellationToken)
    {
        var session = await GetSessionAsync(chatId, cancellationToken);
        if (session.salon_id is null)
        {
            await SendTextAsync(chatId, "ابتدا سالن را انتخاب کنید.", cancellationToken);
            return;
        }

        session.service_id = serviceId;
        session.staff_membership_id = staffId;

        var availability = await sender.Send(new FindBookingAvailabilityQuery(
            session.salon_id.Value,
            [new BookingServiceSelection(serviceId, staffId)]), cancellationToken);

        if (availability is null)
        {
            await SendTextAsync(chatId, "در حال حاضر برای این خدمت زمان آزاد وجود ندارد.", cancellationToken);
            return;
        }

        session.state = "AwaitName";
        await context.SaveChangesAsync(cancellationToken);

        var catalog = await sender.Send(new GetPublicSalonCatalogQuery(session.salon_id.Value), cancellationToken);
        var dateText = catalog is null
            ? availability.StartsAt.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)
            : FormatLocal(availability.StartsAt, catalog.Salon.Timezone);

        await SendTextAsync(chatId, $"نزدیک‌ترین زمان آزاد: {dateText}\nمبلغ کل: {availability.TotalPrice:N0} {availability.Currency}\nبیعانه: {availability.DepositAmountDue:N0} {availability.Currency}\n\nنام و نام خانوادگی شما:", cancellationToken);
    }

    private async Task ShowConfirmationAsync(long chatId, TelegramBookingSession session, CancellationToken cancellationToken)
    {
        if (session.salon_id is null || session.service_id is null)
        {
            await SendTextAsync(chatId, "اطلاعات رزرو کامل نیست. دوباره /book را انتخاب کنید.", cancellationToken);
            return;
        }

        var availability = await sender.Send(new FindBookingAvailabilityQuery(
            session.salon_id.Value,
            [new BookingServiceSelection(session.service_id.Value, session.staff_membership_id)]), cancellationToken);
        if (availability is null)
        {
            await SendTextAsync(chatId, "زمان انتخابی دیگر در دسترس نیست. لطفاً دوباره رزرو را شروع کنید.", cancellationToken);
            return;
        }

        var catalog = await sender.Send(new GetPublicSalonCatalogQuery(session.salon_id.Value), cancellationToken);
        var dateText = catalog is null
            ? availability.StartsAt.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)
            : FormatLocal(availability.StartsAt, catalog.Salon.Timezone);

        await SendTextAsync(chatId,
            $"نام: {session.customer_name}\nموبایل: {session.customer_phone}\nزمان: {dateText}\nمبلغ کل: {availability.TotalPrice:N0} {availability.Currency}\n\nاطلاعات را تأیید می‌کنید؟",
            cancellationToken,
            [new object[] { new { text = "تأیید و ثبت رزرو", callback_data = "confirm" } }]);
    }

    private async Task ConfirmBookingAsync(long chatId, CancellationToken cancellationToken)
    {
        var session = await GetSessionAsync(chatId, cancellationToken);
        if (session.salon_id is null || session.service_id is null ||
            string.IsNullOrWhiteSpace(session.customer_name) || string.IsNullOrWhiteSpace(session.customer_phone))
        {
            await SendTextAsync(chatId, "اطلاعات رزرو کامل نیست. از /book شروع کنید.", cancellationToken);
            return;
        }

        var receipt = await sender.Send(new CreateBookingCommand(
            session.salon_id.Value,
            session.customer_name,
            session.customer_phone,
            null,
            [new BookingServiceSelection(session.service_id.Value, session.staff_membership_id)],
            "Created from Telegram bot",
            "telegram"), cancellationToken);

        await ResetSessionAsync(chatId, cancellationToken);
        await SendTextAsync(chatId,
            $"رزرو با موفقیت ثبت شد.\nکد پیگیری: {receipt.BookingCode}\nوضعیت: تایید شده",
            cancellationToken,
            [new object[] { new { text = "رزرو جدید", callback_data = "book" } }]);
    }

    private async Task CancelByCodeAsync(long chatId, TelegramBookingSession session, string phone, CancellationToken cancellationToken)
    {
        var lookup = await sender.Send(new FindBookingForCancellationQuery(session.booking_code ?? string.Empty, phone), cancellationToken);
        if (lookup is null)
        {
            await ResetSessionAsync(chatId, cancellationToken);
            await SendTextAsync(chatId, "کد رزرو یا شماره موبایل تأیید نشد.", cancellationToken);
            return;
        }

        await sender.Send(new CancelBookingCommand(
            lookup.SalonId,
            lookup.BookingId,
            session.booking_code!,
            phone,
            "Cancelled from Telegram bot"), cancellationToken);

        await ResetSessionAsync(chatId, cancellationToken);
        await SendTextAsync(chatId, "رزرو لغو شد.", cancellationToken);
    }

    private async Task<TelegramBookingSession> GetSessionAsync(long chatId, CancellationToken cancellationToken)
    {
        var session = await context.telegram_booking_sessions.FindAsync([chatId], cancellationToken);
        if (session is not null)
        {
            return session;
        }

        session = new TelegramBookingSession
        {
            chat_id = chatId,
            state = "Idle",
            updated_at = DateTime.UtcNow
        };
        context.telegram_booking_sessions.Add(session);
        await context.SaveChangesAsync(cancellationToken);
        return session;
    }

    private async Task ResetSessionAsync(long chatId, CancellationToken cancellationToken)
    {
        var session = await GetSessionAsync(chatId, cancellationToken);
        session.state = "Idle";
        session.salon_id = null;
        session.service_id = null;
        session.staff_membership_id = null;
        session.customer_name = null;
        session.customer_phone = null;
        session.booking_code = null;
        session.updated_at = DateTime.UtcNow;
        await context.SaveChangesAsync(cancellationToken);
    }

    private async Task SendMenuAsync(long chatId, CancellationToken cancellationToken)
    {
        await SendTextAsync(chatId, "سلام! فقط برای رزرو، بررسی نوبت و لغو رزرو می‌توانی از بات استفاده کنی.", cancellationToken,
            [new object[]
            {
                new { text = "رزرو نوبت", callback_data = "book" },
                new { text = "لغو رزرو", callback_data = "cancel" }
            }]);
    }

    private static string FormatLocal(DateTime utc, string timezone)
    {
        try
        {
            var local = TimeZoneInfo.ConvertTimeFromUtc(utc, TimeZoneInfo.FindSystemTimeZoneById(timezone));
            return local.ToString("yyyy/MM/dd - HH:mm", CultureInfo.GetCultureInfo("fa-IR"));
        }
        catch
        {
            return utc.ToString("yyyy/MM/dd - HH:mm", CultureInfo.InvariantCulture);
        }
    }

    private async Task SendTextAsync(long chatId, string text, CancellationToken cancellationToken, object[][]? keyboard = null)
    {
        var client = httpClientFactory.CreateClient("telegram");
        object payload = keyboard is null
            ? new { chat_id = chatId, text }
            : new { chat_id = chatId, text, reply_markup = new { inline_keyboard = keyboard } };

        await client.PostAsJsonAsync($"bot{_botToken}/sendMessage", payload, cancellationToken);
    }

    private async Task AnswerCallbackAsync(string callbackId, CancellationToken cancellationToken)
    {
        var client = httpClientFactory.CreateClient("telegram");
        await client.PostAsJsonAsync($"bot{_botToken}/answerCallbackQuery", new { callback_query_id = callbackId }, cancellationToken);
    }
}

public sealed class TelegramUpdate
{
    [JsonPropertyName("message")]
    public TelegramMessage? Message { get; set; }

    [JsonPropertyName("callback_query")]
    public TelegramCallbackQuery? CallbackQuery { get; set; }
}

public sealed class TelegramMessage
{
    [JsonPropertyName("text")]
    public string? Text { get; set; }

    [JsonPropertyName("chat")]
    public TelegramChat? Chat { get; set; }
}

public sealed class TelegramChat
{
    [JsonPropertyName("id")]
    public long Id { get; set; }
}

public sealed class TelegramCallbackQuery
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("data")]
    public string? Data { get; set; }

    [JsonPropertyName("message")]
    public TelegramMessage? Message { get; set; }
}
