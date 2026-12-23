using backend.Application.Common.Exceptions;
using backend.Application.Common.Interfaces;
using backend.Domain.Entities;
using FluentValidation.Results;
using ValidationException = backend.Application.Common.Exceptions.ValidationException;

namespace backend.Application.Salons.Commands.SetMySalonSchedule;

public sealed class SetMySalonScheduleCommandHandler(
    IApplicationDbContext context,
    IUser currentUser,
    TimeProvider timeProvider)
    : IRequestHandler<SetMySalonScheduleCommand, Guid>
{
    public async Task<Guid> Handle(SetMySalonScheduleCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(currentUser.Id))
        {
            throw new UnauthorizedAccessException();
        }

        var membership = await context.salon_memberships
            .Include(item => item.user)
            .Include(item => item.staff_profile)
            .SingleOrDefaultAsync(item => item.salon_id == request.SalonId && item.is_active &&
                                          item.user.identity_user_id == currentUser.Id &&
                                          item.staff_profile != null,
                cancellationToken);
        if (membership?.staff_profile is null)
        {
            throw new ForbiddenAccessException();
        }

        var serviceIds = request.Offerings.Select(item => item.ServiceId).ToArray();
        var eligibleServiceIds = await context.services
            .Where(service => service.salon_id == request.SalonId && service.is_active && serviceIds.Contains(service.id))
            .Select(service => service.id)
            .ToListAsync(cancellationToken);
        if (eligibleServiceIds.Count != serviceIds.Length)
        {
            throw new ValidationException(
            [
                new ValidationFailure(nameof(request.Offerings), "Every offered service must be active in this salon.")
            ]);
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var profile = membership.staff_profile;
        profile.is_bookable = request.IsBookable;
        profile.accepts_online = request.AcceptsOnline;
        profile.updated_at = now;

        var oldWorkingHours = await context.staff_working_hours
            .Where(hour => hour.salon_id == request.SalonId && hour.staff_membership_id == membership.id)
            .ToListAsync(cancellationToken);
        context.staff_working_hours.RemoveRange(oldWorkingHours);
        foreach (var hour in request.WorkingHours)
        {
            context.staff_working_hours.Add(new StaffWorkingHour
            {
                id = Guid.NewGuid(),
                salon_id = request.SalonId,
                staff_membership_id = membership.id,
                weekday = hour.Weekday,
                starts_at = hour.StartsAt,
                ends_at = hour.EndsAt,
                created_at = now
            });
        }

        var staffServices = await context.staff_services
            .Where(item => item.salon_id == request.SalonId && item.staff_membership_id == membership.id)
            .ToListAsync(cancellationToken);
        foreach (var staffService in staffServices)
        {
            staffService.is_active = false;
            staffService.updated_at = now;
        }

        foreach (var offering in request.Offerings)
        {
            var staffService = staffServices.SingleOrDefault(item => item.service_id == offering.ServiceId);
            if (staffService is null)
            {
                staffService = new StaffService
                {
                    id = Guid.NewGuid(),
                    salon_id = request.SalonId,
                    staff_membership_id = membership.id,
                    service_id = offering.ServiceId,
                    created_at = now
                };
                context.staff_services.Add(staffService);
            }

            staffService.duration_minutes = offering.DurationMinutes;
            staffService.price_amount = offering.PriceAmount;
            staffService.buffer_before_minutes = offering.BufferBeforeMinutes;
            staffService.buffer_after_minutes = offering.BufferAfterMinutes;
            staffService.is_active = true;
            staffService.updated_at = now;
        }

        await context.SaveChangesAsync(cancellationToken);
        return membership.id;
    }
}