using backend.Domain.Entities;

namespace backend.Application.Bookings.Commands.CancelBooking;

public sealed record CancelBookingCommand(
    Guid SalonId,
    Guid BookingId,
    string BookingCode,
    string CustomerPhone,
    string? Reason) : IRequest<BookingStatus>;

public sealed class CancelBookingCommandValidator : AbstractValidator<CancelBookingCommand>
{
    public CancelBookingCommandValidator()
    {
        RuleFor(command => command.SalonId).NotEmpty();
        RuleFor(command => command.BookingId).NotEmpty();
        RuleFor(command => command.BookingCode).NotEmpty().MaximumLength(32);
        RuleFor(command => command.CustomerPhone).NotEmpty().MaximumLength(32);
        RuleFor(command => command.Reason).MaximumLength(1000);
    }
}