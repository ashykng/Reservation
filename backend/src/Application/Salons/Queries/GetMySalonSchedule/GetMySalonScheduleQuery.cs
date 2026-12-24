using backend.Application.Common.Exceptions;
using backend.Application.Common.Interfaces;
using backend.Application.Salons;

namespace backend.Application.Salons.Queries.GetMySalonSchedule;

public sealed record GetMySalonScheduleQuery(Guid SalonId) : IRequest<StaffMyScheduleResponse>;

public sealed class GetMySalonScheduleQueryHandler(
    IApplicationDbContext context,
    IUser currentUser)
    : IRequestHandler<GetMySalonScheduleQuery, StaffMyScheduleResponse>
{
    public async Task<StaffMyScheduleResponse> Handle(
        GetMySalonScheduleQuery request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(currentUser.Id))
        {
            throw new UnauthorizedAccessException();
        }

        var membership = await context.salon_memberships
            .AsNoTracking()
            .Include(item => item.staff_profile)
                .ThenInclude(profile => profile!.staff_working_hours)
            .SingleOrDefaultAsync(item => item.salon_id == request.SalonId && item.is_active &&
                                          item.user.identity_user_id == currentUser.Id &&
                                          item.staff_profile != null,
                cancellationToken);
        if (membership?.staff_profile is null)
        {
            throw new ForbiddenAccessException();
        }

        var workingHours = membership.staff_profile.staff_working_hours
            .OrderBy(hour => hour.weekday)
            .ThenBy(hour => hour.starts_at)
            .Select(hour => new StaffWorkingHourInput(hour.weekday, hour.starts_at, hour.ends_at))
            .ToArray();
        var offerings = await context.staff_services
            .AsNoTracking()
            .Where(item => item.salon_id == request.SalonId &&
                           item.staff_membership_id == membership.id &&
                           item.is_active && item.service.is_active)
            .OrderBy(item => item.service.name)
            .Select(item => new StaffOfferingInput(
                item.service_id,
                item.duration_minutes,
                item.price_amount,
                item.buffer_before_minutes,
                item.buffer_after_minutes))
            .ToArrayAsync(cancellationToken);

        return new StaffMyScheduleResponse(
            membership.staff_profile.is_bookable,
            membership.staff_profile.accepts_online,
            workingHours,
            offerings);
    }
}
