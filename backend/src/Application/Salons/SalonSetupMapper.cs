using backend.Domain.Entities;

namespace backend.Application.Salons;

public static class SalonSetupMapper
{
    public static SalonSetupResponse Map(
        Salon salon,
        IReadOnlyList<SalonStaffResponse> staff,
        IReadOnlyList<SalonServiceResponse> services)
    {
        var settings = salon.salon_booking_setting!;
        return new SalonSetupResponse(
            new SalonProfileResponse(
                salon.id,
                salon.name,
                salon.slug,
                salon.phone,
                salon.email,
                salon.country_code,
                salon.city,
                salon.address,
                salon.postal_code,
                salon.timezone,
                salon.is_active),
            new SalonBookingSettingsResponse(
                settings.currency,
                settings.allow_online_booking,
                settings.deposit_value,
                settings.min_advance_minutes,
                settings.max_advance_days,
                settings.cancellation_cutoff_minutes,
                settings.allow_customer_cancellation),
            salon.salon_business_hours
                .OrderBy(hour => hour.weekday)
                .ThenBy(hour => hour.opens_at)
                .Select(hour => new SalonBusinessHourInput(hour.weekday, hour.opens_at, hour.closes_at))
                .ToArray(),
            staff,
            services);
    }
}