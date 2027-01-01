using backend.Application.Common.Exceptions;
using backend.Application.Common.Interfaces;
using backend.Application.Salons;

namespace backend.Application.Salons.Queries.GetStaffTimeOff;

public sealed record GetStaffTimeOffQuery(Guid SalonId, Guid StaffMembershipId)
    : IRequest<IReadOnlyList<StaffTimeOffResponse>?>;

public sealed class GetStaffTimeOffQueryHandler(
    IApplicationDbContext context,
    SalonManagementAccess access)
    : IRequestHandler<GetStaffTimeOffQuery, IReadOnlyList<StaffTimeOffResponse>?>
{
    public async Task<IReadOnlyList<StaffTimeOffResponse>?> Handle(
        GetStaffTimeOffQuery request,
        CancellationToken cancellationToken)
    {
        var scope = await access.GetMemberScopeAsync(request.SalonId, cancellationToken);
        if (!scope.CanManage && scope.MembershipId != request.StaffMembershipId)
        {
            throw new ForbiddenAccessException();
        }

        var staffExists = await context.staff_profiles.AnyAsync(
            profile => profile.salon_id == request.SalonId && profile.membership_id == request.StaffMembershipId,
            cancellationToken);
        if (!staffExists)
        {
            return null;
        }

        return await context.staff_time_offs
            .AsNoTracking()
            .Where(timeOff => timeOff.salon_id == request.SalonId && timeOff.staff_membership_id == request.StaffMembershipId)
            .OrderBy(timeOff => timeOff.starts_at)
            .Select(timeOff => new StaffTimeOffResponse(
                timeOff.id,
                timeOff.staff_membership_id,
                timeOff.starts_at,
                timeOff.ends_at,
                timeOff.reason))
            .ToListAsync(cancellationToken);
    }
}