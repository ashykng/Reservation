using backend.Application.Bookings;

namespace backend.Application.Bookings.Commands.CreateBooking;

public sealed record CreateBookingCommand(
    Guid SalonId,
    string CustomerName,
    string CustomerPhone,
    string? CustomerEmail,
    IReadOnlyList<BookingServiceSelection> Services,
    string? CustomerNote,
    string Source = "online") : IRequest<BookingReceipt>;

public sealed class CreateBookingCommandValidator : AbstractValidator<CreateBookingCommand>
{
    public CreateBookingCommandValidator()
    {
        RuleFor(command => command.SalonId).NotEmpty();
        RuleFor(command => command.CustomerName).NotEmpty().MaximumLength(160);
        RuleFor(command => command.CustomerPhone).NotEmpty().MaximumLength(32);
        RuleFor(command => command.CustomerEmail).MaximumLength(254);
        RuleFor(command => command.CustomerNote).MaximumLength(2000);
        RuleFor(command => command.Services)
            .Cascade(CascadeMode.Stop)
            .NotNull()
            .NotEmpty()
            .Must(services => services.Count <= 8)
            .WithMessage("Select no more than eight services.")
            .Must(services => services.Select(service => service.ServiceId).Distinct().Count() == services.Count)
            .WithMessage("A service cannot be selected more than once.");
        RuleForEach(command => command.Services).ChildRules(service =>
        {
            service.RuleFor(item => item.ServiceId).NotEmpty();
        });
    }
}
