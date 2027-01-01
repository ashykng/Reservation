using backend.Application.Common.Interfaces;
using backend.Application.Salons;

namespace backend.Application.Salons.Queries.GetPublicSalons;

public sealed record GetPublicSalonsQuery(
    string? SearchTerm = null,
    string? City = null,
    int Page = 1,
    int PageSize = 20) : IRequest<PublicSalonSearchResult>;

public sealed class GetPublicSalonsQueryValidator : AbstractValidator<GetPublicSalonsQuery>
{
    public GetPublicSalonsQueryValidator()
    {
        RuleFor(query => query.SearchTerm).MaximumLength(100);
        RuleFor(query => query.City).MaximumLength(100);
        RuleFor(query => query.Page).InclusiveBetween(1, 100_000);
        RuleFor(query => query.PageSize).InclusiveBetween(1, 50);
    }
}

public sealed class GetPublicSalonsQueryHandler(IApplicationDbContext context)
    : IRequestHandler<GetPublicSalonsQuery, PublicSalonSearchResult>
{
    public async Task<PublicSalonSearchResult> Handle(
        GetPublicSalonsQuery request,
        CancellationToken cancellationToken)
    {
        var salons = context.salons
            .AsNoTracking()
            .Where(salon => salon.is_active &&
                            salon.salon_booking_setting != null &&
                            salon.salon_booking_setting.allow_online_booking &&
                            salon.services.Any(service => service.is_active &&
                                service.staff_services.Any(staffService => staffService.is_active &&
                                    staffService.duration_minutes > 0 &&
                                    staffService.price_amount >= 0 &&
                                    staffService.buffer_before_minutes >= 0 &&
                                    staffService.buffer_after_minutes >= 0 &&
                                    staffService.staff_profile.is_bookable &&
                                    staffService.staff_profile.accepts_online &&
                                    staffService.staff_profile.salon_membership.is_active)));

        if (!string.IsNullOrWhiteSpace(request.SearchTerm))
        {
            var searchTerm = request.SearchTerm.Trim().ToLower();
            salons = salons.Where(salon => salon.name.ToLower().Contains(searchTerm) ||
                                          salon.slug.ToLower().Contains(searchTerm) ||
                                          (salon.city != null && salon.city.ToLower().Contains(searchTerm)));
        }

        if (!string.IsNullOrWhiteSpace(request.City))
        {
            var city = request.City.Trim().ToLower();
            salons = salons.Where(salon => salon.city != null && salon.city.ToLower().Contains(city));
        }

        var totalCount = await salons.CountAsync(cancellationToken);
        var results = await salons
            .OrderBy(salon => salon.name)
            .ThenBy(salon => salon.id)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(salon => new PublicSalonListItem(
                salon.id,
                salon.name,
                salon.slug,
                salon.phone,
                salon.country_code,
                salon.city,
                salon.address,
                salon.timezone,
                salon.salon_booking_setting!.currency))
            .ToListAsync(cancellationToken);

        return new PublicSalonSearchResult(request.Page, request.PageSize, totalCount, results);
    }
}