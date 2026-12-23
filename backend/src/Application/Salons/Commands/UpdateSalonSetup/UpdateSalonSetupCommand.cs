using backend.Application.Salons;
using backend.Application.Salons.Commands.CreateSalon;

namespace backend.Application.Salons.Commands.UpdateSalonSetup;

public sealed record UpdateSalonSetupCommand(
    Guid SalonId,
    string Name,
    string Slug,
    string Timezone,
    string Currency,
    string? Phone,
    string? Email,
    string? CountryCode,
    string? City,
    string? Address,
    string? PostalCode,
    bool IsActive,
    bool AllowOnlineBooking,
    decimal DepositValue,
    int MinAdvanceMinutes,
    int MaxAdvanceDays,
    int CancellationCutoffMinutes,
    bool AllowCustomerCancellation,
    IReadOnlyList<SalonBusinessHourInput> BusinessHours) : IRequest<SalonSetupResponse>;

public sealed class UpdateSalonSetupCommandValidator : AbstractValidator<UpdateSalonSetupCommand>
{
    public UpdateSalonSetupCommandValidator()
    {
        RuleFor(command => command.SalonId).NotEmpty();
        RuleFor(command => command.Name).NotEmpty().MaximumLength(160);
        RuleFor(command => command.Slug).NotEmpty().MaximumLength(120)
            .Matches("^[a-z0-9]+(?:-[a-z0-9]+)*$");
        RuleFor(command => command.Timezone).NotEmpty().Must(CreateSalonCommandValidator.IsValidTimezone);
        RuleFor(command => command.Currency).NotEmpty().Length(3).Matches("^[A-Za-z]{3}$");
        RuleFor(command => command.Phone).MaximumLength(32);
        RuleFor(command => command.Email).EmailAddress().When(command => !string.IsNullOrWhiteSpace(command.Email));
        RuleFor(command => command.Email).MaximumLength(254);
        RuleFor(command => command.CountryCode).Length(2).When(command => command.CountryCode is not null);
        RuleFor(command => command.City).MaximumLength(100);
        RuleFor(command => command.PostalCode).MaximumLength(24);
        RuleFor(command => command.DepositValue).GreaterThanOrEqualTo(0);
        RuleFor(command => command.MinAdvanceMinutes).GreaterThanOrEqualTo(0);
        RuleFor(command => command.MaxAdvanceDays).GreaterThan(0);
        RuleFor(command => command.CancellationCutoffMinutes).GreaterThanOrEqualTo(0);
        RuleFor(command => command.BusinessHours)
            .Cascade(CascadeMode.Stop)
            .NotNull()
            .Must(hours => hours.Count > 0)
            .WithMessage("At least one salon business hour is required.")
            .Must(SalonManagementValidation.AreValidHours)
            .WithMessage("Business hours must use weekdays from 0 to 6 and have a valid, unique time range.");
    }
}