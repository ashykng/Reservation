using backend.Application.Common.Exceptions;
using backend.Application.Common.Interfaces;
using backend.Application.Salons;
using backend.Domain.Entities;

namespace backend.Application.Salons.Queries.GetSalonCalendar;

public sealed record GetSalonCalendarQuery(
    Guid SalonId,
    DateTime From,
    DateTime To,
    Guid? StaffMembershipId) : IRequest<IReadOnlyList<SalonCalendarBooking>>;

public sealed class GetSalonCalendarQueryValidator : AbstractValidator<GetSalonCalendarQuery>
{
    public GetSalonCalendarQueryValidator()
    {
        RuleFor(query => query.SalonId).NotEmpty();
        RuleFor(query => query.From).Must(value => value.Kind == DateTimeKind.Utc)
            .WithMessage("From must be a UTC timestamp.");
        RuleFor(query => query.To).Must(value => value.Kind == DateTimeKind.Utc)
            .WithMessage("To must be a UTC timestamp.");
        RuleFor(query => query.To).GreaterThan(query => query.From);
        RuleFor(query => query).Must(query => query.To - query.From <= TimeSpan.FromDays(31))
            .WithMessage("The calendar range cannot exceed 31 days.");
    }
}

public sealed class GetSalonCalendarQueryHandler(
    IApplicationDbContext context,
    SalonManagementAccess access)
    : IRequestHandler<GetSalonCalendarQuery, IReadOnlyList<SalonCalendarBooking>>
{
    public async Task<IReadOnlyList<SalonCalendarBooking>> Handle(
        GetSalonCalendarQuery request,
        CancellationToken cancellationToken)
    {
        var scope = await access.GetMemberScopeAsync(request.SalonId, cancellationToken);
        var staffMembershipId = request.StaffMembershipId;
        if (!scope.CanManage)
        {
            if (staffMembershipId.HasValue && staffMembershipId != scope.MembershipId)
            {
                throw new ForbiddenAccessException();
            }

            staffMembershipId = scope.MembershipId;
        }

        if (staffMembershipId.HasValue && !await context.salon_memberships.AnyAsync(
                membership => membership.salon_id == request.SalonId && membership.id == staffMembershipId,
                cancellationToken))
        {
            return [];
        }

        var bookings = await context.bookings
            .AsNoTracking()
            .Where(booking => booking.salon_id == request.SalonId && booking.status_info.code == nameof(BookingStatus.Confirmed) &&
                              booking.booking_items.Any(item => item.busy_period.LowerBound < request.To &&
                                  item.busy_period.UpperBound > request.From &&
                                  (!staffMembershipId.HasValue || item.staff_membership_id == staffMembershipId)))
            .Include(booking => booking.salon_customer)
            .Include(booking => booking.booking_items)
                .ThenInclude(item => item.staff_service)
                    .ThenInclude(staffService => staffService.staff_profile)
                        .ThenInclude(profile => profile.salon_membership)
                            .ThenInclude(membership => membership.user)
            .Include(booking => booking.payments)
            .OrderBy(booking => booking.booking_items.Min(item => item.starts_at))
            .ToListAsync(cancellationToken);

        return bookings.Select(booking =>
        {
            var items = booking.booking_items
                .Where(item => !staffMembershipId.HasValue || item.staff_membership_id == staffMembershipId)
                .OrderBy(item => item.starts_at)
                .Select(item => new SalonCalendarBookingItem(
                    item.service_id,
                    item.service_name_snapshot,
                    item.staff_membership_id,
                    item.staff_service.staff_profile.public_name ?? item.staff_service.staff_profile.salon_membership.user.full_name,
                    item.starts_at,
                    item.duration_minutes,
                    item.price_amount))
                .ToArray();

            var paymentAmount = booking.payments.Where(payment => payment.paid_at.HasValue).Sum(payment => payment.amount);
            return new SalonCalendarBooking(
                booking.id,
                booking.booking_code,
                booking.status.ToString(),
                booking.salon_customer.full_name,
                booking.salon_customer.phone,
                booking.salon_customer.email,
                booking.customer_note,
                booking.internal_note,
                items.Min(item => item.StartsAt),
                items.Max(item => item.StartsAt.AddMinutes(item.DurationMinutes)),
                booking.total_price_amount,
                booking.deposit_amount_due,
                paymentAmount,
                booking.currency,
                items);
        }).ToArray();
    }
}