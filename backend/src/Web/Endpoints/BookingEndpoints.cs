using backend.Application.Bookings.Commands.CancelBooking;
using backend.Application.Bookings.Commands.CreateBooking;
using backend.Application.Bookings.Commands.RegisterBookingPayment;
using backend.Application.Bookings.Queries.FindBookingAvailability;
using backend.Application.Bookings.Queries.GetBookingPaymentHistory;

namespace backend.Web.Endpoints;

public sealed class BookingEndpoints : IEndpointGroup
{
    public static string? RoutePrefix => "/api/bookings";

    public static void Map(RouteGroupBuilder groupBuilder)
    {
        groupBuilder.MapPost(FindAvailability, "availability");
        groupBuilder.MapPost(CreateBooking, "");
        groupBuilder.MapPost(Cancel, "{bookingId:guid}/cancel");
        groupBuilder.MapPost(RegisterManualPayment, "{bookingId:guid}/payments").RequireAuthorization();
        groupBuilder.MapGet(GetPaymentHistory, "{bookingId:guid}/payments").RequireAuthorization();
    }

    public static async Task<IResult> FindAvailability(
        ISender sender,
        FindBookingAvailabilityQuery query,
        CancellationToken cancellationToken)
    {
        var availability = await sender.Send(query, cancellationToken);
        return availability is null ? Results.NotFound() : Results.Ok(availability);
    }

    public static async Task<IResult> CreateBooking(
        ISender sender,
        CreateBookingCommand command,
        CancellationToken cancellationToken)
    {
        var booking = await sender.Send(command, cancellationToken);
        return Results.Ok(booking);
    }

    public static async Task<IResult> Cancel(
        ISender sender,
        Guid bookingId,
        CancelBookingRequest request,
        CancellationToken cancellationToken)
    {
        var status = await sender.Send(new CancelBookingCommand(
            request.SalonId,
            bookingId,
            request.BookingCode,
            request.CustomerPhone,
            request.Reason), cancellationToken);

        return Results.Ok(new CancelBookingResponse(bookingId, status.ToString()));
    }

    public static async Task<IResult> RegisterManualPayment(
        ISender sender,
        Guid bookingId,
        RegisterManualPaymentRequest request,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        var payment = await sender.Send(new RegisterBookingPaymentCommand(
            request.SalonId,
            bookingId,
            "manual",
            request.Reference,
            request.IdempotencyKey,
            request.Amount,
            request.Currency,
            timeProvider.GetUtcNow().UtcDateTime), cancellationToken);

        return Results.Ok(payment);
    }

    public static async Task<IResult> GetPaymentHistory(
        ISender sender,
        Guid bookingId,
        Guid salonId,
        CancellationToken cancellationToken)
    {
        var history = await sender.Send(new GetBookingPaymentHistoryQuery(salonId, bookingId), cancellationToken);
        return history is null ? Results.NotFound() : Results.Ok(history);
    }
}

public sealed record CancelBookingRequest(Guid SalonId, string BookingCode, string CustomerPhone, string? Reason);

public sealed record CancelBookingResponse(Guid BookingId, string Status);

public sealed record RegisterManualPaymentRequest(
    Guid SalonId,
    string IdempotencyKey,
    decimal Amount,
    string Currency,
    string? Reference);
