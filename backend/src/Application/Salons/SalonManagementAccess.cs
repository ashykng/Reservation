using backend.Application.Common.Exceptions;
using backend.Application.Common.Interfaces;

namespace backend.Application.Salons;

public sealed class SalonManagementAccess(IApplicationDbContext context, IUser user)
{
    public async Task<SalonMemberScope> GetMemberScopeAsync(Guid salonId, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(user.Id))
        {
            throw new UnauthorizedAccessException();
        }

        var membership = await context.salon_memberships
            .Where(item => item.salon_id == salonId && item.is_active && item.user.identity_user_id == user.Id)
            .Select(item => new
            {
                item.id,
                CanManage = item.salon_position != null && item.salon_position.can_manage
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (membership is null)
        {
            throw new ForbiddenAccessException();
        }

        return new SalonMemberScope(membership.id, membership.CanManage);
    }

    public async Task EnsureManagerAsync(Guid salonId, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(user.Id))
        {
            throw new UnauthorizedAccessException();
        }

        var isManager = await context.salon_memberships.AnyAsync(membership =>
            membership.salon_id == salonId && membership.is_active &&
            membership.user.identity_user_id == user.Id &&
            membership.salon_position != null &&
            membership.salon_position.can_manage,
            cancellationToken);

        if (!isManager)
        {
            throw new ForbiddenAccessException();
        }
    }

    public async Task EnsureMemberAsync(Guid salonId, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(user.Id))
        {
            throw new UnauthorizedAccessException();
        }

        var isMember = await context.salon_memberships.AnyAsync(membership =>
            membership.salon_id == salonId && membership.is_active &&
            membership.user.identity_user_id == user.Id,
            cancellationToken);

        if (!isMember)
        {
            throw new ForbiddenAccessException();
        }
    }
}

public sealed record SalonMemberScope(Guid MembershipId, bool CanManage);