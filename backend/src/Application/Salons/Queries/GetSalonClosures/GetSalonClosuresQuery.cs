using backend.Application.Common.Interfaces;
using backend.Application.Salons;

namespace backend.Application.Salons.Queries.GetSalonClosures;

public sealed record GetSalonClosuresQuery(Guid SalonId) : IRequest<IReadOnlyList<SalonClosureResponse>>;

public sealed class GetSalonClosuresQueryHandler(
    IApplicationDbContext context,
    SalonManagementAccess access)
    : IRequestHandler<GetSalonClosuresQuery, IReadOnlyList<SalonClosureResponse>>
{
    public async Task<IReadOnlyList<SalonClosureResponse>> Handle(
        GetSalonClosuresQuery request,
        CancellationToken cancellationToken)
    {
        await access.EnsureManagerAsync(request.SalonId, cancellationToken);
        return await context.salon_closures
            .AsNoTracking()
            .Where(closure => closure.salon_id == request.SalonId)
            .OrderBy(closure => closure.starts_at)
            .Select(closure => new SalonClosureResponse(closure.id, closure.starts_at, closure.ends_at, closure.reason))
            .ToListAsync(cancellationToken);
    }
}