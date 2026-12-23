using backend.Application.Common.Interfaces;
using backend.Application.Salons;
using backend.Domain.Entities;
using FluentValidation.Results;
using ValidationException = backend.Application.Common.Exceptions.ValidationException;

namespace backend.Application.Salons.Commands.CreateSalonService;

public sealed class CreateSalonServiceCommandHandler(
    IApplicationDbContext context,
    SalonManagementAccess access,
    TimeProvider timeProvider)
    : IRequestHandler<CreateSalonServiceCommand, Guid>
{
    public async Task<Guid> Handle(CreateSalonServiceCommand request, CancellationToken cancellationToken)
    {
        await access.EnsureManagerAsync(request.SalonId, cancellationToken);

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

        var service = new Service
        {
            id = Guid.NewGuid(),
            salon_id = request.SalonId,
            category_id = category?.id,
            name = request.Name.Trim(),
            description = NormalizeOptional(request.Description),
            default_duration_minutes = request.DefaultDurationMinutes,
            default_price_amount = request.DefaultPriceAmount,
            deposit_value = request.DepositValue,
            sort_order = 0,
            is_active = true,
            created_at = now,
            updated_at = now
        };

        foreach (var assignment in request.StaffServices)
        {
            service.staff_services.Add(new StaffService
            {
                id = Guid.NewGuid(),
                salon_id = request.SalonId,
                staff_membership_id = assignment.StaffMembershipId,
                service_id = service.id,
                duration_minutes = assignment.DurationMinutes,
                price_amount = assignment.PriceAmount,
                buffer_before_minutes = assignment.BufferBeforeMinutes,
                buffer_after_minutes = assignment.BufferAfterMinutes,
                is_active = true,
                created_at = now,
                updated_at = now
            });
        }

        context.services.Add(service);
        await context.SaveChangesAsync(cancellationToken);
        return service.id;
    }

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}