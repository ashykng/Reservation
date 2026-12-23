using backend.Application.Common.Interfaces;
using backend.Application.Salons;
using backend.Domain.Entities;

namespace backend.Application.Salons.Queries.GetSalonSetup;

public sealed class GetSalonSetupQueryHandler(
    IApplicationDbContext context,
    SalonManagementAccess access)
    : IRequestHandler<GetSalonSetupQuery, SalonSetupResponse?>
{
    public async Task<SalonSetupResponse?> Handle(GetSalonSetupQuery request, CancellationToken cancellationToken)
    {
        var salon = await context.salons
            .AsNoTracking()
            .Include(item => item.salon_booking_setting)
            .Include(item => item.salon_business_hours)
            .SingleOrDefaultAsync(item => item.id == request.SalonId, cancellationToken);
        if (salon is null)
        {
            return null;
        }

        await access.EnsureManagerAsync(request.SalonId, cancellationToken);

        var memberships = await context.salon_memberships
            .AsNoTracking()
            .Where(item => item.salon_id == request.SalonId)
            .Include(item => item.user)
            .Include(item => item.salon_position)
            .Include(item => item.staff_profile)
                .ThenInclude(profile => profile!.staff_working_hours)
            .OrderBy(item => item.user.full_name)
            .ToListAsync(cancellationToken);
        var staff = memberships
            .Where(item => item.staff_profile is not null)
            .Select(item => new SalonStaffResponse(
                item.id,
                item.user_id,
                item.user.full_name,
                item.user.phone,
                item.user.email,
                item.salon_position?.name,
                item.salon_position?.can_manage ?? false,
                item.staff_profile!.public_name,
                item.staff_profile.biography,
                item.staff_profile.is_bookable,
                item.staff_profile.accepts_online,
                item.is_active,
                item.staff_profile.staff_working_hours
                    .OrderBy(hour => hour.weekday)
                    .ThenBy(hour => hour.starts_at)
                    .Select(hour => new StaffWorkingHourInput(hour.weekday, hour.starts_at, hour.ends_at))
                    .ToArray()))
            .ToArray();

        var salonServices = await context.services
            .AsNoTracking()
            .Where(item => item.salon_id == request.SalonId)
            .Include(item => item.service_category)
            .Include(item => item.staff_services)
            .OrderBy(item => item.sort_order)
            .ThenBy(item => item.name)
            .ToListAsync(cancellationToken);
        var services = salonServices.Select(item => new SalonServiceResponse(
                item.id,
                item.category_id,
                item.service_category?.name,
                item.name,
                item.description,
                item.default_duration_minutes,
                item.default_price_amount,
                item.deposit_value,
                item.is_active,
                item.staff_services
                    .OrderBy(staffService => staffService.staff_membership_id)
                    .Select(staffService => new StaffServiceInput(
                        staffService.staff_membership_id,
                        staffService.duration_minutes,
                        staffService.price_amount,
                        staffService.buffer_before_minutes,
                        staffService.buffer_after_minutes))
                    .ToArray()))
            .ToArray();

        return SalonSetupMapper.Map(salon, staff, services);
    }
}