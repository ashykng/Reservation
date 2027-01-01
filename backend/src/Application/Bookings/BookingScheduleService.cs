using backend.Application.Common.Interfaces;
using backend.Domain.Entities;
using FluentValidation.Results;
using ValidationException = backend.Application.Common.Exceptions.ValidationException;

namespace backend.Application.Bookings;

public sealed class BookingScheduleService(
    IApplicationDbContext context,
    BookingScheduleCalculator calculator,
    TimeProvider timeProvider)
{
    public async Task<BookingAvailability?> FindEarliestAsync(
        Guid salonId,
        IReadOnlyList<BookingServiceSelection> services,
        CancellationToken cancellationToken)
    {
        if (services.Count is 0 or > 8 || services.Select(service => service.ServiceId).Distinct().Count() != services.Count)
        {
            throw new ValidationException(
            [
                new ValidationFailure(nameof(services), "Select between one and eight distinct services.")
            ]);
        }

        var salon = await context.salons
            .Include(item => item.salon_booking_setting)
            .SingleOrDefaultAsync(item => item.id == salonId, cancellationToken);

        if (salon is null || !salon.is_active || salon.salon_booking_setting is null ||
            !salon.salon_booking_setting.allow_online_booking)
        {
            throw new ValidationException(
            [
                new ValidationFailure(nameof(salonId), "The salon is unavailable for online booking.")
            ]);
        }

        var setting = salon.salon_booking_setting;
        if (setting.max_advance_days < 0 || setting.min_advance_minutes < 0)
        {
            throw new ValidationException(
            [
                new ValidationFailure(nameof(salonId), "The salon booking window is not configured correctly.")
            ]);
        }

        TimeZoneInfo timeZone;
        try
        {
            timeZone = TimeZoneInfo.FindSystemTimeZoneById(salon.timezone);
        }
        catch (TimeZoneNotFoundException)
        {
            throw new ValidationException(
            [
                new ValidationFailure(nameof(salonId), "The salon timezone is invalid.")
            ]);
        }
        catch (InvalidTimeZoneException)
        {
            throw new ValidationException(
            [
                new ValidationFailure(nameof(salonId), "The salon timezone is invalid.")
            ]);
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var earliestAppointment = now.AddMinutes(setting.min_advance_minutes);
        var latestAppointment = now.AddDays(setting.max_advance_days);
        if (earliestAppointment > latestAppointment)
        {
            return null;
        }

        var firstLocalDate = TimeZoneInfo.ConvertTimeFromUtc(earliestAppointment, timeZone).Date;
        var lastLocalDate = TimeZoneInfo.ConvertTimeFromUtc(latestAppointment, timeZone).Date;
        var requestedServiceIds = services.Select(service => service.ServiceId).ToArray();
        var candidates = await context.staff_services
            .Where(item => item.salon_id == salonId && requestedServiceIds.Contains(item.service_id) &&
                           item.is_active && item.duration_minutes > 0 && item.price_amount >= 0 &&
                           item.buffer_before_minutes >= 0 && item.buffer_after_minutes >= 0 &&
                           item.service.is_active && item.staff_profile.is_bookable && item.staff_profile.accepts_online &&
                           item.staff_profile.salon_membership.is_active)
            .Select(item => new StaffServiceData(
                item.service_id,
                item.staff_membership_id,
                item.service.name,
                item.duration_minutes,
                item.price_amount,
                item.buffer_before_minutes,
                item.buffer_after_minutes,
                item.service.deposit_value))
            .ToListAsync(cancellationToken);

        if (services.Any(service => !candidates.Any(candidate => candidate.ServiceId == service.ServiceId &&
                (!service.StaffMembershipId.HasValue || candidate.StaffMembershipId == service.StaffMembershipId))))
        {
            return null;
        }

        var staffIds = candidates.Select(candidate => candidate.StaffMembershipId).Distinct().ToArray();
        var weekdays = Enumerable.Range(0, (lastLocalDate - firstLocalDate).Days + 1)
            .Select(offset => (short)firstLocalDate.AddDays(offset).DayOfWeek)
            .Distinct()
            .ToArray();
        var businessHours = await context.salon_business_hours
            .Where(hour => hour.salon_id == salonId && weekdays.Contains(hour.weekday))
            .ToListAsync(cancellationToken);
        var staffHours = await context.staff_working_hours
            .Where(hour => hour.salon_id == salonId && staffIds.Contains(hour.staff_membership_id) && weekdays.Contains(hour.weekday))
            .ToListAsync(cancellationToken);

        var queryStart = GetUtcBoundary(firstLocalDate, timeZone);
        var queryEnd = GetUtcBoundary(lastLocalDate.AddDays(1), timeZone);
        var closures = await context.salon_closures
            .Where(closure => closure.salon_id == salonId && closure.starts_at < queryEnd && closure.ends_at > queryStart)
            .ToListAsync(cancellationToken);
        var timeOffs = await context.staff_time_offs
            .Where(timeOff => timeOff.salon_id == salonId && staffIds.Contains(timeOff.staff_membership_id) &&
                              timeOff.starts_at < queryEnd && timeOff.ends_at > queryStart)
            .ToListAsync(cancellationToken);
        var existingItems = await context.booking_items
            .Where(item => item.salon_id == salonId && staffIds.Contains(item.staff_membership_id) &&
                           item.is_blocking && item.busy_period.LowerBound < queryEnd &&
                           item.busy_period.UpperBound > queryStart &&
                           item.booking.status_info.code == nameof(BookingStatus.Confirmed))
            .Include(item => item.booking)
            .ThenInclude(booking => booking.payments)
            .ToListAsync(cancellationToken);

        var existingIntervals = existingItems
            .Where(item => item.booking.hold_expires_at is null || item.booking.hold_expires_at > now ||
                           item.booking.payments.Where(payment => payment.paid_at.HasValue).Sum(payment => payment.amount) >=
                           item.booking.deposit_amount_due)
            .GroupBy(item => item.staff_membership_id)
            .ToDictionary(
                group => group.Key,
                group => (IReadOnlyList<BookingTimeInterval>)group
                    .Select(item => new BookingTimeInterval(item.busy_period.LowerBound, item.busy_period.UpperBound))
                    .ToArray());

        for (var localDate = firstLocalDate; localDate <= lastLocalDate; localDate = localDate.AddDays(1))
        {
            var dayStartUtc = GetUtcBoundary(localDate, timeZone);
            var dayEndUtc = GetUtcBoundary(localDate.AddDays(1), timeZone);
            var dayEarliest = earliestAppointment > dayStartUtc ? earliestAppointment : dayStartUtc;
            var dayLatest = latestAppointment < dayEndUtc ? latestAppointment : dayEndUtc.AddTicks(-1);
            if (dayEarliest > dayLatest)
            {
                continue;
            }

            var dayOptions = new List<BookingSchedulingOption>();
            foreach (var candidate in candidates)
            {
                var workingIntervals = GetWorkingIntervals(
                    localDate,
                    timeZone,
                    businessHours,
                    staffHours.Where(hour => hour.staff_membership_id == candidate.StaffMembershipId),
                    closures,
                    timeOffs.Where(timeOff => timeOff.staff_membership_id == candidate.StaffMembershipId));

                dayOptions.Add(new BookingSchedulingOption(
                    candidate.ServiceId,
                    candidate.StaffMembershipId,
                    candidate.ServiceName,
                    candidate.DurationMinutes,
                    candidate.PriceAmount,
                    candidate.BufferBeforeMinutes,
                    candidate.BufferAfterMinutes,
                    Math.Clamp(candidate.ServiceDepositValue ?? setting.deposit_value, 0, candidate.PriceAmount),
                    workingIntervals,
                    existingIntervals.GetValueOrDefault(candidate.StaffMembershipId, [])));
            }

            var availability = calculator.FindEarliestSlot(services, dayOptions, dayEarliest, dayLatest);
            if (availability is not null)
            {
                return availability with { Currency = setting.currency };
            }
        }

        return null;
    }

    private static IReadOnlyList<BookingTimeInterval> GetWorkingIntervals(
        DateTime localDate,
        TimeZoneInfo timeZone,
        IReadOnlyList<SalonBusinessHour> businessHours,
        IEnumerable<StaffWorkingHour> staffHours,
        IReadOnlyList<SalonClosure> closures,
        IEnumerable<StaffTimeOff> timeOffs)
    {
        var workingIntervals = new List<BookingTimeInterval>();
        var weekday = (short)localDate.DayOfWeek;

        foreach (var salonHour in businessHours.Where(hour => hour.weekday == weekday))
        {
            foreach (var staffHour in staffHours.Where(hour => hour.weekday == weekday))
            {
                var start = salonHour.opens_at > staffHour.starts_at ? salonHour.opens_at : staffHour.starts_at;
                var end = salonHour.closes_at < staffHour.ends_at ? salonHour.closes_at : staffHour.ends_at;
                if (start >= end)
                {
                    continue;
                }

                var utcStart = TryConvertLocalToUtc(localDate.Add(start.ToTimeSpan()), timeZone);
                var utcEnd = TryConvertLocalToUtc(localDate.Add(end.ToTimeSpan()), timeZone);
                if (utcStart is null || utcEnd is null || utcStart >= utcEnd)
                {
                    continue;
                }

                var available = new List<BookingTimeInterval>
                {
                    new(utcStart.Value, utcEnd.Value)
                };
                var unavailable = closures
                    .Select(closure => new BookingTimeInterval(closure.starts_at, closure.ends_at))
                    .Concat(timeOffs.Select(timeOff => new BookingTimeInterval(timeOff.starts_at, timeOff.ends_at)));

                foreach (var blocked in unavailable)
                {
                    available = available.SelectMany(interval => Subtract(interval, blocked)).ToList();
                    if (available.Count == 0)
                    {
                        break;
                    }
                }

                workingIntervals.AddRange(available);
            }
        }

        return workingIntervals;
    }

    private static IEnumerable<BookingTimeInterval> Subtract(BookingTimeInterval interval, BookingTimeInterval blocked)
    {
        if (blocked.StartsAt >= interval.EndsAt || blocked.EndsAt <= interval.StartsAt)
        {
            yield return interval;
            yield break;
        }

        if (blocked.StartsAt > interval.StartsAt)
        {
            yield return new BookingTimeInterval(interval.StartsAt, blocked.StartsAt);
        }

        if (blocked.EndsAt < interval.EndsAt)
        {
            yield return new BookingTimeInterval(blocked.EndsAt, interval.EndsAt);
        }
    }

    private static DateTime GetUtcBoundary(DateTime localDate, TimeZoneInfo timeZone)
    {
        var local = DateTime.SpecifyKind(localDate, DateTimeKind.Unspecified);
        while (timeZone.IsInvalidTime(local))
        {
            local = local.AddMinutes(1);
        }

        return TimeZoneInfo.ConvertTimeToUtc(local, timeZone);
    }

    private static DateTime? TryConvertLocalToUtc(DateTime local, TimeZoneInfo timeZone)
    {
        var unspecified = DateTime.SpecifyKind(local, DateTimeKind.Unspecified);
        if (timeZone.IsInvalidTime(unspecified))
        {
            return null;
        }

        return TimeZoneInfo.ConvertTimeToUtc(unspecified, timeZone);
    }

    private sealed record StaffServiceData(
        Guid ServiceId,
        Guid StaffMembershipId,
        string ServiceName,
        int DurationMinutes,
        decimal PriceAmount,
        int BufferBeforeMinutes,
        int BufferAfterMinutes,
        decimal? ServiceDepositValue);
}