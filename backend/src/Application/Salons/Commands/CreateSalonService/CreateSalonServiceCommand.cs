using backend.Application.Salons;

namespace backend.Application.Salons.Commands.CreateSalonService;

public sealed record CreateSalonServiceCommand(
    Guid SalonId,
    string Name,
    string? Description,
    string? CategoryName,
    int DefaultDurationMinutes,
    decimal DefaultPriceAmount,
    decimal? DepositValue,
    IReadOnlyList<StaffServiceInput> StaffServices) : IRequest<Guid>;

public sealed class CreateSalonServiceCommandValidator : AbstractValidator<CreateSalonServiceCommand>
{
    public CreateSalonServiceCommandValidator()
    {
        RuleFor(command => command.SalonId).NotEmpty();
        RuleFor(command => command.Name).NotEmpty().MaximumLength(160);
        RuleFor(command => command.Description).MaximumLength(4000);
        RuleFor(command => command.CategoryName).MaximumLength(120);
        RuleFor(command => command.DefaultDurationMinutes).InclusiveBetween(1, 1440);
        RuleFor(command => command.DefaultPriceAmount).GreaterThanOrEqualTo(0);
        RuleFor(command => command.DepositValue).GreaterThanOrEqualTo(0).When(command => command.DepositValue.HasValue);
        RuleFor(command => command.DepositValue)
            .LessThanOrEqualTo(command => command.DefaultPriceAmount)
            .When(command => command.DepositValue.HasValue);
        RuleFor(command => command.StaffServices)
            .Cascade(CascadeMode.Stop)
            .NotNull()
            .NotEmpty()
            .Must(assignments => assignments.Select(item => item.StaffMembershipId).Distinct().Count() == assignments.Count)
            .WithMessage("A staff member can only be assigned to this service once.");
        RuleForEach(command => command.StaffServices).ChildRules(assignment =>
        {
            assignment.RuleFor(item => item.StaffMembershipId).NotEmpty();
            assignment.RuleFor(item => item.DurationMinutes).InclusiveBetween(1, 1440);
            assignment.RuleFor(item => item.PriceAmount).GreaterThanOrEqualTo(0);
            assignment.RuleFor(item => item.BufferBeforeMinutes).GreaterThanOrEqualTo(0);
            assignment.RuleFor(item => item.BufferAfterMinutes).GreaterThanOrEqualTo(0);
        });
    }
}