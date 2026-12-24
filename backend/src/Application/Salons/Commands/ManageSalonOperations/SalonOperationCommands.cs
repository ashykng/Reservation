using backend.Application.Common.Exceptions;
using backend.Application.Common.Interfaces;
using backend.Domain.Entities;
using FluentValidation.Results;
using ValidationException = backend.Application.Common.Exceptions.ValidationException;

namespace backend.Application.Salons.Commands.ManageSalonOperations;

public sealed record CreateSalonClosureCommand(
    Guid SalonId,
    DateTime StartsAt,
    DateTime EndsAt,
    string? Reason) : IRequest<Guid>;

public sealed class CreateSalonClosureCommandValidator : AbstractValidator<CreateSalonClosureCommand>
{
    public CreateSalonClosureCommandValidator()
    {
        RuleFor(command => command.SalonId).NotEmpty();
        RuleFor(command => command.StartsAt).Must(SalonOperationValidation.IsUtc);
        RuleFor(command => command.EndsAt).Must(SalonOperationValidation.IsUtc).GreaterThan(command => command.StartsAt);
        RuleFor(command => command.Reason).MaximumLength(500);
    }
}

public sealed class CreateSalonClosureCommandHandler(
    IApplicationDbContext context,
    SalonManagementAccess access,
    TimeProvider timeProvider)
    : IRequestHandler<CreateSalonClosureCommand, Guid>
{
    public async Task<Guid> Handle(CreateSalonClosureCommand request, CancellationToken cancellationToken)
    {
        await access.EnsureManagerAsync(request.SalonId, cancellationToken);
        var conflicts = await context.booking_items.AnyAsync(item =>
            item.salon_id == request.SalonId && item.booking.status_info.code == nameof(BookingStatus.Confirmed) &&
            item.busy_period.LowerBound < request.EndsAt && item.busy_period.UpperBound > request.StartsAt,
            cancellationToken);
        if (conflicts)
        {
            throw SalonOperationValidation.Conflict(nameof(request.StartsAt));
        }

        var closure = new SalonClosure
        {
            id = Guid.NewGuid(),
            salon_id = request.SalonId,
            starts_at = request.StartsAt,
            ends_at = request.EndsAt,
            reason = SalonOperationValidation.NormalizeOptional(request.Reason),
            created_at = timeProvider.GetUtcNow().UtcDateTime
        };
        context.salon_closures.Add(closure);
        await context.SaveChangesAsync(cancellationToken);
        return closure.id;
    }
}

public sealed record DeleteSalonClosureCommand(Guid SalonId, Guid ClosureId) : IRequest<bool>;

public sealed class DeleteSalonClosureCommandHandler(
    IApplicationDbContext context,
    SalonManagementAccess access) : IRequestHandler<DeleteSalonClosureCommand, bool>
{
    public async Task<bool> Handle(DeleteSalonClosureCommand request, CancellationToken cancellationToken)
    {
        await access.EnsureManagerAsync(request.SalonId, cancellationToken);
        var closure = await context.salon_closures.SingleOrDefaultAsync(
            item => item.salon_id == request.SalonId && item.id == request.ClosureId,
            cancellationToken);
        if (closure is null)
        {
            return false;
        }

        context.salon_closures.Remove(closure);
        await context.SaveChangesAsync(cancellationToken);
        return true;
    }
}

public sealed record CreateStaffTimeOffCommand(
    Guid SalonId,
    Guid StaffMembershipId,
    DateTime StartsAt,
    DateTime EndsAt,
    string? Reason) : IRequest<Guid>;

public sealed class CreateStaffTimeOffCommandValidator : AbstractValidator<CreateStaffTimeOffCommand>
{
    public CreateStaffTimeOffCommandValidator()
    {
        RuleFor(command => command.SalonId).NotEmpty();
        RuleFor(command => command.StaffMembershipId).NotEmpty();
        RuleFor(command => command.StartsAt).Must(SalonOperationValidation.IsUtc);
        RuleFor(command => command.EndsAt).Must(SalonOperationValidation.IsUtc).GreaterThan(command => command.StartsAt);
        RuleFor(command => command.Reason).MaximumLength(500);
    }
}

public sealed class CreateStaffTimeOffCommandHandler(
    IApplicationDbContext context,
    SalonManagementAccess access,
    TimeProvider timeProvider) : IRequestHandler<CreateStaffTimeOffCommand, Guid>
{
    public async Task<Guid> Handle(CreateStaffTimeOffCommand request, CancellationToken cancellationToken)
    {
        var scope = await access.GetMemberScopeAsync(request.SalonId, cancellationToken);
        if (!scope.CanManage && scope.MembershipId != request.StaffMembershipId)
        {
            throw new ForbiddenAccessException();
        }

        var staffExists = await context.staff_profiles.AnyAsync(profile =>
            profile.salon_id == request.SalonId && profile.membership_id == request.StaffMembershipId &&
            profile.salon_membership.is_active, cancellationToken);
        if (!staffExists)
        {
            throw new ValidationException(
            [
                new ValidationFailure(nameof(request.StaffMembershipId), "The staff member is not active in this salon.")
            ]);
        }

        var conflicts = await context.booking_items.AnyAsync(item =>
            item.salon_id == request.SalonId && item.staff_membership_id == request.StaffMembershipId &&
            item.booking.status_info.code == nameof(BookingStatus.Confirmed) && item.busy_period.LowerBound < request.EndsAt &&
            item.busy_period.UpperBound > request.StartsAt, cancellationToken);
        if (conflicts)
        {
            throw SalonOperationValidation.Conflict(nameof(request.StartsAt));
        }

        var timeOff = new StaffTimeOff
        {
            id = Guid.NewGuid(),
            salon_id = request.SalonId,
            staff_membership_id = request.StaffMembershipId,
            starts_at = request.StartsAt,
            ends_at = request.EndsAt,
            reason = SalonOperationValidation.NormalizeOptional(request.Reason),
            created_at = timeProvider.GetUtcNow().UtcDateTime
        };
        context.staff_time_offs.Add(timeOff);
        await context.SaveChangesAsync(cancellationToken);
        return timeOff.id;
    }
}

public sealed record DeleteStaffTimeOffCommand(Guid SalonId, Guid StaffMembershipId, Guid TimeOffId) : IRequest<bool>;

public sealed class DeleteStaffTimeOffCommandHandler(
    IApplicationDbContext context,
    SalonManagementAccess access) : IRequestHandler<DeleteStaffTimeOffCommand, bool>
{
    public async Task<bool> Handle(DeleteStaffTimeOffCommand request, CancellationToken cancellationToken)
    {
        var scope = await access.GetMemberScopeAsync(request.SalonId, cancellationToken);
        if (!scope.CanManage && scope.MembershipId != request.StaffMembershipId)
        {
            throw new ForbiddenAccessException();
        }

        var timeOff = await context.staff_time_offs.SingleOrDefaultAsync(item =>
            item.salon_id == request.SalonId && item.staff_membership_id == request.StaffMembershipId &&
            item.id == request.TimeOffId, cancellationToken);
        if (timeOff is null)
        {
            return false;
        }

        context.staff_time_offs.Remove(timeOff);
        await context.SaveChangesAsync(cancellationToken);
        return true;
    }
}

public sealed record UpdateSalonStaffCommand(
    Guid SalonId,
    Guid StaffMembershipId,
    string? PublicName,
    string? Biography,
    string? DisplayColor,
    bool IsBookable,
    bool AcceptsOnline,
    bool IsActive) : IRequest<bool>;

public sealed class UpdateSalonStaffCommandValidator : AbstractValidator<UpdateSalonStaffCommand>
{
    public UpdateSalonStaffCommandValidator()
    {
        RuleFor(command => command.SalonId).NotEmpty();
        RuleFor(command => command.StaffMembershipId).NotEmpty();
        RuleFor(command => command.PublicName).MaximumLength(160);
        RuleFor(command => command.Biography).MaximumLength(4000);
        RuleFor(command => command.DisplayColor).MaximumLength(16);
    }
}

public sealed class UpdateSalonStaffCommandHandler(
    IApplicationDbContext context,
    SalonManagementAccess access,
    TimeProvider timeProvider) : IRequestHandler<UpdateSalonStaffCommand, bool>
{
    public async Task<bool> Handle(UpdateSalonStaffCommand request, CancellationToken cancellationToken)
    {
        await access.EnsureManagerAsync(request.SalonId, cancellationToken);
        var membership = await context.salon_memberships
            .Include(item => item.staff_profile)
            .Include(item => item.salon_position)
            .SingleOrDefaultAsync(item => item.salon_id == request.SalonId && item.id == request.StaffMembershipId,
                cancellationToken);
        if (membership?.staff_profile is null)
        {
            return false;
        }

        if (!request.IsActive && membership.is_active && membership.salon_position?.can_manage == true)
        {
            var activeManagers = await context.salon_memberships.CountAsync(item =>
                item.salon_id == request.SalonId && item.is_active && item.position_id.HasValue &&
                item.salon_position != null && item.salon_position.can_manage, cancellationToken);
            if (activeManagers <= 1)
            {
                throw new ValidationException(
                [
                    new ValidationFailure(nameof(request.IsActive), "The salon must have at least one active manager.")
                ]);
            }
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;
        membership.is_active = request.IsActive;
        membership.updated_at = now;
        membership.staff_profile.public_name = SalonOperationValidation.NormalizeOptional(request.PublicName);
        membership.staff_profile.biography = SalonOperationValidation.NormalizeOptional(request.Biography);
        membership.staff_profile.display_color = SalonOperationValidation.NormalizeOptional(request.DisplayColor);
        membership.staff_profile.is_bookable = request.IsActive && request.IsBookable;
        membership.staff_profile.accepts_online = request.AcceptsOnline;
        membership.staff_profile.updated_at = now;

        await context.SaveChangesAsync(cancellationToken);
        return true;
    }
}

public sealed record UpdateSalonServiceCommand(
    Guid SalonId,
    Guid ServiceId,
    string Name,
    string? Description,
    string? CategoryName,
    int DefaultDurationMinutes,
    decimal DefaultPriceAmount,
    decimal? DepositValue,
    bool IsActive,
    IReadOnlyList<StaffServiceInput> StaffServices) : IRequest<bool>;

public sealed class UpdateSalonServiceCommandValidator : AbstractValidator<UpdateSalonServiceCommand>
{
    public UpdateSalonServiceCommandValidator()
    {
        RuleFor(command => command.SalonId).NotEmpty();
        RuleFor(command => command.ServiceId).NotEmpty();
        RuleFor(command => command.Name).NotEmpty().MaximumLength(160);
        RuleFor(command => command.Description).MaximumLength(4000);
        RuleFor(command => command.CategoryName).MaximumLength(120);
        RuleFor(command => command.DefaultDurationMinutes).InclusiveBetween(1, 1440);
        RuleFor(command => command.DefaultPriceAmount).GreaterThanOrEqualTo(0);
        RuleFor(command => command.DepositValue).GreaterThanOrEqualTo(0)
            .When(command => command.DepositValue.HasValue);
        RuleFor(command => command.DepositValue).LessThanOrEqualTo(command => command.DefaultPriceAmount)
            .When(command => command.DepositValue.HasValue);
        RuleFor(command => command.StaffServices)
            .Cascade(CascadeMode.Stop)
            .NotNull()
            .Must(assignments => assignments.Select(item => item.StaffMembershipId).Distinct().Count() == assignments.Count)
            .WithMessage("A staff member can only be assigned to this service once.")
            .Must((command, assignments) => !command.IsActive || assignments.Count > 0)
            .WithMessage("An active service must be assigned to at least one staff member.");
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

public sealed class UpdateSalonServiceCommandHandler(
    IApplicationDbContext context,
    SalonManagementAccess access,
    TimeProvider timeProvider) : IRequestHandler<UpdateSalonServiceCommand, bool>
{
    public async Task<bool> Handle(UpdateSalonServiceCommand request, CancellationToken cancellationToken)
    {
        await access.EnsureManagerAsync(request.SalonId, cancellationToken);
        var service = await context.services
            .Include(item => item.staff_services)
            .SingleOrDefaultAsync(item => item.salon_id == request.SalonId && item.id == request.ServiceId,
                cancellationToken);
        if (service is null)
        {
            return false;
        }

        var staffIds = request.StaffServices.Select(item => item.StaffMembershipId).ToArray();
        var eligibleStaffIds = await context.salon_memberships
            .Where(membership => membership.salon_id == request.SalonId && membership.is_active &&
                                 staffIds.Contains(membership.id) && membership.staff_profile != null &&
                                 membership.staff_profile.is_bookable)
            .Select(membership => membership.id)
            .ToListAsync(cancellationToken);
        if (eligibleStaffIds.Count != staffIds.Length)
        {
            throw new ValidationException(
            [
                new ValidationFailure(nameof(request.StaffServices), "Every assigned staff member must be active and bookable in this salon.")
            ]);
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;
        ServiceCategory? category = null;
        if (!string.IsNullOrWhiteSpace(request.CategoryName))
        {
            var categoryName = request.CategoryName.Trim();
            category = await context.service_categories.SingleOrDefaultAsync(
                item => item.salon_id == request.SalonId && item.name == categoryName,
                cancellationToken);
            if (category is null)
            {
                category = new ServiceCategory
                {
                    id = Guid.NewGuid(),
                    salon_id = request.SalonId,
                    name = categoryName,
                    sort_order = 0,
                    is_active = true
                };
                context.service_categories.Add(category);
            }
        }

        service.name = request.Name.Trim();
        service.description = SalonOperationValidation.NormalizeOptional(request.Description);
        service.category_id = category?.id;
        service.default_duration_minutes = request.DefaultDurationMinutes;
        service.default_price_amount = request.DefaultPriceAmount;
        service.deposit_value = request.DepositValue;
        service.is_active = request.IsActive;
        service.updated_at = now;

        foreach (var assignment in service.staff_services)
        {
            assignment.is_active = false;
            assignment.updated_at = now;
        }

        foreach (var input in request.StaffServices)
        {
            var assignment = service.staff_services.SingleOrDefault(item => item.staff_membership_id == input.StaffMembershipId);
            if (assignment is null)
            {
                assignment = new StaffService
                {
                    id = Guid.NewGuid(),
                    salon_id = request.SalonId,
                    service_id = request.ServiceId,
                    staff_membership_id = input.StaffMembershipId,
                    created_at = now
                };
                service.staff_services.Add(assignment);
            }

            assignment.duration_minutes = input.DurationMinutes;
            assignment.price_amount = input.PriceAmount;
            assignment.buffer_before_minutes = input.BufferBeforeMinutes;
            assignment.buffer_after_minutes = input.BufferAfterMinutes;
            assignment.is_active = request.IsActive;
            assignment.updated_at = now;
        }

        await context.SaveChangesAsync(cancellationToken);
        return true;
    }
}

internal static class SalonOperationValidation
{
    public static bool IsUtc(DateTime value) => value.Kind == DateTimeKind.Utc;

    public static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    public static ValidationException Conflict(string propertyName) => new(
    [
        new ValidationFailure(propertyName, "The time range overlaps an existing confirmed booking.")
    ]);
}