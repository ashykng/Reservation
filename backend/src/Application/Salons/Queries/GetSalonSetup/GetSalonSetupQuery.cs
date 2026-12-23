using backend.Application.Salons;

namespace backend.Application.Salons.Queries.GetSalonSetup;

public sealed record GetSalonSetupQuery(Guid SalonId) : IRequest<SalonSetupResponse?>;

public sealed class GetSalonSetupQueryValidator : AbstractValidator<GetSalonSetupQuery>
{
    public GetSalonSetupQueryValidator()
    {
        RuleFor(query => query.SalonId).NotEmpty();
    }
}