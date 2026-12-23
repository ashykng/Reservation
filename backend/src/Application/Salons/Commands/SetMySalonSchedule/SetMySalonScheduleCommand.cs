using backend.Application.Salons;

namespace backend.Application.Salons.Commands.SetMySalonSchedule;

public sealed record SetMySalonScheduleCommand(
    Guid SalonId,
    bool IsBookable,
    bool AcceptsOnline,
    IReadOnlyList<StaffWorkingHourInput> WorkingHours,
    IReadOnlyList<StaffOfferingInput> Offerings) : IRequest<Guid>;

public sealed class SetMySalonScheduleCommandValidator : AbstractValidator<SetMySalonScheduleCommand>
{
    public SetMySalonScheduleCommandValidator()
    {
        RuleFor(command => command.SalonId).NotEmpty();
        RuleFor(command => command.WorkingHours)
            .Cascade(CascadeMode.Stop)
            .NotNull()
            .Must(SalonManagementValidation.AreValidHours)
            .WithMessage("Working hours must use weekdays from 0 to 6 and have valid, non-overlapping time ranges.");
        RuleFor(command => command.Offerings)
            .Cascade(CascadeMode.Stop)
            .NotNull()
            .Must(offerings => offerings.Select(item => item.ServiceId).Distinct().Count() == offerings.Count)
            .WithMessage("A service can only be offered once.")
            .Must((command, offerings) => !command.IsBookable || offerings.Count > 0)
            .WithMessage("A bookable staff member must offer at least one service.");
        RuleForEach(command => command.Offerings).ChildRules(offering =>
        {
            offering.RuleFor(item => item.ServiceId).NotEmpty();
            offering.RuleFor(item => item.DurationMinutes).InclusiveBetween(1, 1440);
            offering.RuleFor(item => item.PriceAmount).GreaterThanOrEqualTo(0);
            offering.RuleFor(item => item.BufferBeforeMinutes).GreaterThanOrEqualTo(0);
            offering.RuleFor(item => item.BufferAfterMinutes).GreaterThanOrEqualTo(0);
        });
    }
}