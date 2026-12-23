using backend.Application.Salons;

namespace backend.Application.Salons.Commands.AddSalonStaff;

public sealed record AddSalonStaffCommand(
    Guid SalonId,
    string Email,
    string FullName,
    string? Phone,
    string PositionName,
    string? PositionDescription,
    bool CanManage,
    string? PublicName,
    string? Biography,
    string? DisplayColor,
    bool IsBookable,
    bool AcceptsOnline,
    IReadOnlyList<StaffWorkingHourInput> WorkingHours) : IRequest<Guid>;

public sealed class AddSalonStaffCommandValidator : AbstractValidator<AddSalonStaffCommand>
{
    public AddSalonStaffCommandValidator()
    {
        RuleFor(command => command.SalonId).NotEmpty();
        RuleFor(command => command.Email).NotEmpty().EmailAddress().MaximumLength(254);
        RuleFor(command => command.FullName).NotEmpty().MaximumLength(160);
        RuleFor(command => command.Phone).MaximumLength(32);
        RuleFor(command => command.PositionName).NotEmpty().MaximumLength(120)
            .Must(name => !string.Equals(name.Trim(), "Owner", StringComparison.OrdinalIgnoreCase))
            .WithMessage("The owner position cannot be assigned to another staff member.");
        RuleFor(command => command.PositionDescription).MaximumLength(2000);
        RuleFor(command => command.PublicName).MaximumLength(160);
        RuleFor(command => command.DisplayColor).MaximumLength(16);
        RuleFor(command => command.WorkingHours)
            .Cascade(CascadeMode.Stop)
            .NotNull()
            .Must(hours => hours.Count > 0)
            .WithMessage("At least one staff working hour is required.")
            .Must(SalonManagementValidation.AreValidHours)
            .WithMessage("Working hours must use weekdays from 0 to 6 and have a valid, unique time range.");
    }
}