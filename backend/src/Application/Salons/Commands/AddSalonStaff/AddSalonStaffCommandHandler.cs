using backend.Application.Common.Interfaces;
using backend.Application.Salons;
using backend.Domain.Entities;
using FluentValidation.Results;
using ValidationException = backend.Application.Common.Exceptions.ValidationException;

namespace backend.Application.Salons.Commands.AddSalonStaff;

public sealed class AddSalonStaffCommandHandler(
    IApplicationDbContext context,
    IIdentityService identityService,
    SalonManagementAccess access,
    TimeProvider timeProvider)
    : IRequestHandler<AddSalonStaffCommand, Guid>
{
    public async Task<Guid> Handle(AddSalonStaffCommand request, CancellationToken cancellationToken)
    {
        await access.EnsureManagerAsync(request.SalonId, cancellationToken);

        var identityUserId = await identityService.FindUserIdByEmailAsync(request.Email.Trim());
        if (string.IsNullOrWhiteSpace(identityUserId))
        {
            throw new ValidationException(
            [
                new ValidationFailure(nameof(request.Email), "The staff member must register an account before being added.")
            ]);
        }

        var phone = NormalizeOptional(request.Phone);
        var domainUser = await context.users.SingleOrDefaultAsync(
            user => user.identity_user_id == identityUserId,
            cancellationToken);
        if (phone is not null && await context.users.AnyAsync(
                user => user.phone == phone && (domainUser == null || user.id != domainUser.id),
                cancellationToken))
        {
            throw new ValidationException(
            [
                new ValidationFailure(nameof(request.Phone), "This phone number is already assigned to another user.")
            ]);
        }

        var positionName = request.PositionName.Trim();
        var position = await context.salon_positions.SingleOrDefaultAsync(
            item => item.salon_id == request.SalonId && item.name == positionName,
            cancellationToken);
        var now = timeProvider.GetUtcNow().UtcDateTime;
        if (position is null)
        {
            position = new SalonPosition
            {
                id = Guid.NewGuid(),
                salon_id = request.SalonId,
                name = positionName,
                description = NormalizeOptional(request.PositionDescription),
                can_manage = request.CanManage,
                is_active = true,
                created_at = now
            };
            context.salon_positions.Add(position);
        }
        else if (position.can_manage != request.CanManage)
        {
            throw new ValidationException(
            [
                new ValidationFailure(nameof(request.CanManage), "This position already has a different management permission.")
            ]);
        }
        else if (!position.is_active)
        {
            position.is_active = true;
        }
        position.description = NormalizeOptional(request.PositionDescription);

        if (domainUser is null)
        {
            domainUser = new User
            {
                id = Guid.NewGuid(),
                identity_user_id = identityUserId,
                full_name = request.FullName.Trim(),
                email = request.Email.Trim(),
                phone = phone,
                is_active = true,
                created_at = now,
                updated_at = now
            };
            context.users.Add(domainUser);
        }
        else
        {
            domainUser.full_name = request.FullName.Trim();
            domainUser.email = request.Email.Trim();
            domainUser.phone = phone ?? domainUser.phone;
            domainUser.is_active = true;
            domainUser.updated_at = now;
        }

        var membership = await context.salon_memberships
            .Include(item => item.staff_profile)
            .SingleOrDefaultAsync(
                item => item.salon_id == request.SalonId && item.user_id == domainUser.id,
                cancellationToken);
        if (membership?.is_active == true)
        {
            throw new ValidationException(
            [
                new ValidationFailure(nameof(request.Email), "This person is already an active member of the salon.")
            ]);
        }

        var isNewMembership = membership is null;
        membership ??= new SalonMembership
        {
            id = Guid.NewGuid(),
            salon_id = request.SalonId,
            user_id = domainUser.id,
            joined_at = now,
            created_at = now
        };
        membership.position_id = position.id;
        membership.is_active = true;
        membership.updated_at = now;

        var profile = membership.staff_profile;
        if (profile is null)
        {
            profile = new StaffProfile
            {
                membership_id = membership.id,
                salon_id = request.SalonId,
                created_at = now
            };
            membership.staff_profile = profile;
        }

        profile.public_name = NormalizeOptional(request.PublicName);
        profile.biography = NormalizeOptional(request.Biography);
        profile.display_color = NormalizeOptional(request.DisplayColor);
        profile.is_bookable = request.IsBookable;
        profile.accepts_online = request.AcceptsOnline;
        profile.updated_at = now;

        if (isNewMembership)
        {
            context.salon_memberships.Add(membership);
        }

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

        await context.SaveChangesAsync(cancellationToken);
        return membership.id;
    }

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}