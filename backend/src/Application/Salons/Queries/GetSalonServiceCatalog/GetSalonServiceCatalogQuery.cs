using backend.Application.Salons;

namespace backend.Application.Salons.Queries.GetSalonServiceCatalog;

public sealed record GetSalonServiceCatalogQuery(Guid SalonId) : IRequest<IReadOnlyList<SalonServiceCatalogItem>>;

public sealed class GetSalonServiceCatalogQueryValidator : AbstractValidator<GetSalonServiceCatalogQuery>
{
    public GetSalonServiceCatalogQueryValidator()
    {
        RuleFor(query => query.SalonId).NotEmpty();
    }
}