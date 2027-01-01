using backend.Application.Bookings;

namespace backend.Application.Bookings.Commands.RegisterBookingPayment;

public sealed record RegisterBookingPaymentCommand(
    Guid SalonId,
    Guid BookingId,
    string Provider,
    string? ProviderReference,
    string IdempotencyKey,
    decimal Amount,
    string Currency,
    DateTime PaidAt) : IRequest<BookingPaymentReceipt>;

public sealed class RegisterBookingPaymentCommandValidator : AbstractValidator<RegisterBookingPaymentCommand>
{
    public RegisterBookingPaymentCommandValidator()
    {
        RuleFor(command => command.SalonId).NotEmpty();
        RuleFor(command => command.BookingId).NotEmpty();
        RuleFor(command => command.Provider).NotEmpty().MaximumLength(40);
        RuleFor(command => command.ProviderReference).MaximumLength(180);
        RuleFor(command => command.IdempotencyKey).NotEmpty().MaximumLength(120);
        RuleFor(command => command.Amount).GreaterThan(0);
        RuleFor(command => command.Currency).Length(3);
        RuleFor(command => command.PaidAt).Must(value => value.Kind == DateTimeKind.Utc)
            .WithMessage("PaidAt must be a UTC timestamp.");
    }
}