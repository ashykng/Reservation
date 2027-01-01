using backend.Application.Common.Interfaces;
using backend.Application.Salons;

namespace backend.Application.Salons.Queries.GetSalonServiceCatalog;

public sealed class GetSalonServiceCatalogQueryHandler(
    IApplicationDbContext context,
    SalonManagementAccess access)
    : IRequestHandler<GetSalonServiceCatalogQuery, IReadOnlyList<SalonServiceCatalogItem>>
{
    public async Task<IReadOnlyList<SalonServiceCatalogItem>> Handle(
        GetSalonServiceCatalogQuery request,
        CancellationToken cancellationToken)
    {
        await access.EnsureMemberAsync(request.SalonId, cancellationToken);

        return await context.services
            .AsNoTracking()
            .Where(service => service.salon_id == request.SalonId && service.is_active)
            .OrderBy(service => service.sort_order)
            .ThenBy(service => service.name)
            .Select(service => new SalonServiceCatalogItem(
                service.id,
                service.category_id,
                service.service_category == null ? null : service.service_category.name,
                service.name,
                service.description,
                service.default_duration_minutes,
                service.default_price_amount,
                service.deposit_value))
            .ToListAsync(cancellationToken);
    }
}