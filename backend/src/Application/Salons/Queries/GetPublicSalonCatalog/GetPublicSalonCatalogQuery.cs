using backend.Application.Common.Interfaces;
using backend.Application.Salons;

namespace backend.Application.Salons.Queries.GetPublicSalonCatalog;

public sealed record GetPublicSalonCatalogQuery(Guid SalonId) : IRequest<PublicSalonCatalogResponse?>;

public sealed class GetPublicSalonCatalogQueryValidator : AbstractValidator<GetPublicSalonCatalogQuery>
{
    public GetPublicSalonCatalogQueryValidator()
    {
        RuleFor(query => query.SalonId).NotEmpty();
    }
}

public sealed class GetPublicSalonCatalogQueryHandler(IApplicationDbContext context)
    : IRequestHandler<GetPublicSalonCatalogQuery, PublicSalonCatalogResponse?>
{
    public async Task<PublicSalonCatalogResponse?> Handle(
        GetPublicSalonCatalogQuery request,
        CancellationToken cancellationToken)
    {
        var salon = await context.salons
            .AsNoTracking()
            .Where(item => item.id == request.SalonId && item.is_active &&
                           item.salon_booking_setting != null &&
                           item.salon_booking_setting.allow_online_booking)
            .Select(item => new
            {
                item.id,
                item.name,
                item.slug,
                item.phone,
                item.country_code,
                item.city,
                item.address,
                item.timezone,
                Currency = item.salon_booking_setting!.currency,
                item.salon_booking_setting!.min_advance_minutes,
                item.salon_booking_setting.max_advance_days,
                item.salon_booking_setting.cancellation_cutoff_minutes,
                item.salon_booking_setting.allow_customer_cancellation
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (salon is null)
        {
            return null;
        }

        var offers = await context.staff_services
            .AsNoTracking()
            .Where(staffService => staffService.salon_id == request.SalonId &&
                                   staffService.is_active &&
                                   staffService.duration_minutes > 0 &&
                                   staffService.price_amount >= 0 &&
                                   staffService.buffer_before_minutes >= 0 &&
                                   staffService.buffer_after_minutes >= 0 &&
                                   staffService.service.is_active &&
                                   staffService.staff_profile.is_bookable &&
                                   staffService.staff_profile.accepts_online &&
                                   staffService.staff_profile.salon_membership.is_active)
            .OrderBy(staffService => staffService.service.sort_order)
            .ThenBy(staffService => staffService.service.name)
            .ThenBy(staffService => staffService.staff_profile.public_name)
            .ThenBy(staffService => staffService.staff_membership_id)
            .Select(staffService => new PublicSalonOfferRow(
                staffService.service_id,
                staffService.service.category_id,
                staffService.service.service_category == null ? null : staffService.service.service_category.name,
                staffService.service.name,
                staffService.service.description,
                staffService.staff_membership_id,
                staffService.staff_profile.public_name,
                staffService.duration_minutes,
                staffService.price_amount))
            .ToListAsync(cancellationToken);

        var services = offers
            .GroupBy(offer => new
            {
                offer.ServiceId,
                offer.CategoryId,
                offer.CategoryName,
                offer.ServiceName,
                offer.Description
            })
            .Select(group => new PublicSalonServiceItem(
                group.Key.ServiceId,
                group.Key.CategoryId,
                group.Key.CategoryName,
                group.Key.ServiceName,
                group.Key.Description,
                group.Select(offer => new PublicSalonServiceOption(
                    offer.StaffMembershipId,
                    string.IsNullOrWhiteSpace(offer.StaffName) ? "Salon staff" : offer.StaffName,
                    offer.DurationMinutes,
                    offer.PriceAmount)).ToArray()))
            .ToArray();

        return new PublicSalonCatalogResponse(
            new PublicSalonListItem(
                salon.id,
                salon.name,
                salon.slug,
                salon.phone,
                salon.country_code,
                salon.city,
                salon.address,
                salon.timezone,
                salon.Currency),
            new PublicSalonBookingInfo(
                salon.min_advance_minutes,
                salon.max_advance_days,
                salon.cancellation_cutoff_minutes,
                salon.allow_customer_cancellation),
            services);
    }

    private sealed record PublicSalonOfferRow(
        Guid ServiceId,
        Guid? CategoryId,
        string? CategoryName,
        string ServiceName,
        string? Description,
        Guid StaffMembershipId,
        string? StaffName,
        int DurationMinutes,
        decimal PriceAmount);
}