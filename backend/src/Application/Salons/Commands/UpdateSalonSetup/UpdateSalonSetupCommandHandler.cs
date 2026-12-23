using backend.Application.Common.Interfaces;
using backend.Application.Salons;
using backend.Domain.Entities;
using FluentValidation.Results;
using ValidationException = backend.Application.Common.Exceptions.ValidationException;

namespace backend.Application.Salons.Commands.UpdateSalonSetup;

public sealed class UpdateSalonSetupCommandHandler(
    IApplicationDbContext context,
    SalonManagementAccess access,
    TimeProvider timeProvider)
    : IRequestHandler<UpdateSalonSetupCommand, SalonSetupResponse>
{
    public async Task<SalonSetupResponse> Handle(UpdateSalonSetupCommand request, CancellationToken cancellationToken)
    {
        await access.EnsureManagerAsync(request.SalonId, cancellationToken);

        var salon = await context.salons
            .Include(item => item.salon_booking_setting)
            .Include(item => item.salon_business_hours)
            .SingleOrDefaultAsync(item => item.id == request.SalonId, cancellationToken);
        if (salon?.salon_booking_setting is null)
        {
            throw new ValidationException(
            [
                new ValidationFailure(nameof(request.SalonId), "The salon setup could not be found.")
            ]);
        }

        if (await context.salons.AnyAsync(
                item => item.id != request.SalonId && item.slug == request.Slug,
                cancellationToken))
        {
            throw new ValidationException(
            [
                new ValidationFailure(nameof(request.Slug), "This salon slug is already in use.")
            ]);
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;
        salon.name = request.Name.Trim();
        salon.slug = request.Slug;
        salon.timezone = request.Timezone;
        salon.phone = NormalizeOptional(request.Phone);
        salon.email = NormalizeOptional(request.Email);
        salon.country_code = NormalizeOptional(request.CountryCode)?.ToUpperInvariant();
        salon.city = NormalizeOptional(request.City);
        salon.address = NormalizeOptional(request.Address);
        salon.postal_code = NormalizeOptional(request.PostalCode);
        salon.is_active = request.IsActive;
        salon.updated_at = now;

        var settings = salon.salon_booking_setting;
        settings.currency = request.Currency.ToUpperInvariant();
        settings.allow_online_booking = request.AllowOnlineBooking;
        settings.deposit_value = request.DepositValue;
        settings.min_advance_minutes = request.MinAdvanceMinutes;
        settings.max_advance_days = request.MaxAdvanceDays;
        settings.cancellation_cutoff_minutes = request.CancellationCutoffMinutes;
        settings.allow_customer_cancellation = request.AllowCustomerCancellation;
        settings.updated_at = now;

        context.salon_business_hours.RemoveRange(salon.salon_business_hours);
        foreach (var hour in request.BusinessHours)
        {
            context.salon_business_hours.Add(new SalonBusinessHour
            {
                id = Guid.NewGuid(),
                salon_id = request.SalonId,
                weekday = hour.Weekday,
                opens_at = hour.OpensAt,
                closes_at = hour.ClosesAt,
                created_at = now
            });
        }

        await context.SaveChangesAsync(cancellationToken);
        salon.salon_business_hours = request.BusinessHours.Select(hour => new SalonBusinessHour
        {
            salon_id = request.SalonId,
            weekday = hour.Weekday,
            opens_at = hour.OpensAt,
            closes_at = hour.ClosesAt
        }).ToList();

        return SalonSetupMapper.Map(salon, [], []);
    }

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}