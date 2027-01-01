using backend.Application.Common.Interfaces;
using backend.Application.Salons;
using backend.Domain.Entities;
using FluentValidation.Results;
using ValidationException = backend.Application.Common.Exceptions.ValidationException;

namespace backend.Application.Salons.Commands.CreateSalon;

public sealed class CreateSalonCommandHandler(
    IApplicationDbContext context,
    IUser currentUser,
    IIdentityService identityService,
    TimeProvider timeProvider)
    : IRequestHandler<CreateSalonCommand, SalonSetupResponse>
{
    public async Task<SalonSetupResponse> Handle(CreateSalonCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(currentUser.Id))
        {
            throw new UnauthorizedAccessException();
        }

        var identityEmail = await identityService.GetUserNameAsync(currentUser.Id);
        if (string.IsNullOrWhiteSpace(identityEmail))
        {
            throw new UnauthorizedAccessException();
        }

        if (await context.salons.AnyAsync(salon => salon.slug == request.Slug, cancellationToken))
        {
            throw new ValidationException(
            [
                new ValidationFailure(nameof(request.Slug), "This salon slug is already in use.")
            ]);
        }

        var phone = NormalizeOptional(request.Phone);
        var domainUser = await context.users.SingleOrDefaultAsync(
            user => user.identity_user_id == currentUser.Id,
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

        var now = timeProvider.GetUtcNow().UtcDateTime;
        if (domainUser is null)
        {
            domainUser = new User
            {
                id = Guid.NewGuid(),
                identity_user_id = currentUser.Id,
                full_name = NormalizeOptional(request.OwnerName) ?? identityEmail,
                email = NormalizeOptional(request.Email) ?? identityEmail,
                phone = phone,
                is_active = true,
                created_at = now,
                updated_at = now
            };
            context.users.Add(domainUser);
        }
        else
        {
            domainUser.full_name = NormalizeOptional(request.OwnerName) ?? domainUser.full_name;
            domainUser.email = NormalizeOptional(request.Email) ?? identityEmail;
            domainUser.phone = phone ?? domainUser.phone;
            domainUser.is_active = true;
            domainUser.updated_at = now;
        }

        var salonId = Guid.NewGuid();
        var ownerPosition = new SalonPosition
        {
            id = Guid.NewGuid(),
            salon_id = salonId,
            name = "Owner",
            description = "Salon owner",
            can_manage = true,
            is_active = true,
            created_at = now
        };
        var salon = new Salon
        {
            id = salonId,
            name = request.Name.Trim(),
            slug = request.Slug,
            phone = phone,
            email = NormalizeOptional(request.Email),
            country_code = NormalizeOptional(request.CountryCode)?.ToUpperInvariant(),
            city = NormalizeOptional(request.City),
            address = NormalizeOptional(request.Address),
            postal_code = NormalizeOptional(request.PostalCode),
            timezone = request.Timezone,
            is_active = true,
            created_at = now,
            updated_at = now,
            salon_positions = { ownerPosition }
        };

        salon.salon_memberships.Add(new SalonMembership
        {
            id = Guid.NewGuid(),
            salon_id = salonId,
            user_id = domainUser.id,
            position_id = ownerPosition.id,
            is_active = true,
            joined_at = now,
            created_at = now,
            updated_at = now
        });
        salon.salon_booking_setting = new SalonBookingSetting
        {
            salon_id = salonId,
            currency = request.Currency.ToUpperInvariant(),
            allow_online_booking = request.AllowOnlineBooking,
            auto_confirm_without_deposit = true,
            deposit_value = request.DepositValue,
            min_advance_minutes = request.MinAdvanceMinutes,
            max_advance_days = request.MaxAdvanceDays,
            cancellation_cutoff_minutes = request.CancellationCutoffMinutes,
            pending_payment_ttl_minutes = 30,
            allow_customer_cancellation = request.AllowCustomerCancellation,
            updated_at = now
        };

        foreach (var hour in request.BusinessHours)
        {
            salon.salon_business_hours.Add(new SalonBusinessHour
            {
                id = Guid.NewGuid(),
                salon_id = salonId,
                weekday = hour.Weekday,
                opens_at = hour.OpensAt,
                closes_at = hour.ClosesAt,
                created_at = now
            });
        }

        context.salons.Add(salon);
        await context.SaveChangesAsync(cancellationToken);

        return SalonSetupMapper.Map(salon, [], []);
    }

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}