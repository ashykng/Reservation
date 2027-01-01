namespace backend.Application.Bookings;

public sealed class BookingScheduleCalculator
{
    public BookingAvailability? FindEarliestSlot(
        IReadOnlyList<BookingServiceSelection> services,
        IReadOnlyList<BookingSchedulingOption> options,
        DateTime earliestStart,
        DateTime latestStart)
    {
        if (services.Count == 0 || earliestStart > latestStart)
        {
            return null;
        }

        BookingAvailability? best = null;
        var scheduledItems = new List<BookingScheduledItem>();

        Search(0, earliestStart, null);

        return best;

        void Search(int serviceIndex, DateTime availableFrom, DateTime? firstStart)
        {
            if (serviceIndex == services.Count)
            {
                var candidate = new BookingAvailability(
                    scheduledItems[0].StartsAt,
                    scheduledItems[^1].EndsAt,
                    scheduledItems.Sum(item => item.PriceAmount),
                    scheduledItems.Sum(item => item.DepositAmountDue),
                    string.Empty,
                    scheduledItems.ToArray());

                if (best is null || candidate.StartsAt < best.StartsAt ||
                    candidate.StartsAt == best.StartsAt && candidate.EstimatedEndAt < best.EstimatedEndAt)
                {
                    best = candidate;
                }

                return;
            }

            var selection = services[serviceIndex];
            var serviceOptions = options
                .Where(option => option.ServiceId == selection.ServiceId &&
                                 (!selection.StaffMembershipId.HasValue || option.StaffMembershipId == selection.StaffMembershipId))
                .OrderBy(option => option.StaffMembershipId)
                .ToArray();
            if (serviceOptions.Length == 0)
            {
                return;
            }

            var remainingDuration = 0;
            foreach (var remainingService in services.Skip(serviceIndex + 1))
            {
                var minimumDuration = options
                    .Where(option => option.ServiceId == remainingService.ServiceId && option.DurationMinutes > 0 &&
                                     (!remainingService.StaffMembershipId.HasValue ||
                                      option.StaffMembershipId == remainingService.StaffMembershipId))
                    .Select(option => option.DurationMinutes)
                    .DefaultIfEmpty(int.MaxValue)
                    .Min();
                if (minimumDuration == int.MaxValue)
                {
                    return;
                }

                remainingDuration = checked(remainingDuration + minimumDuration);
            }

            foreach (var option in serviceOptions)
            {
                if (option.DurationMinutes <= 0 || option.BufferBeforeMinutes < 0 || option.BufferAfterMinutes < 0)
                {
                    continue;
                }

                var bookedIntervals = option.BookedIntervals
                    .Concat(scheduledItems
                        .Where(item => item.StaffMembershipId == option.StaffMembershipId)
                        .Select(item => new BookingTimeInterval(
                            item.StartsAt.AddMinutes(-item.BufferBeforeMinutes),
                            item.EndsAt.AddMinutes(item.BufferAfterMinutes))))
                    .ToArray();

                var startsAt = FindEarliestStart(option, availableFrom, latestStart, bookedIntervals);
                if (!startsAt.HasValue)
                {
                    continue;
                }

                var endsAt = startsAt.Value.AddMinutes(option.DurationMinutes);
                var candidateFirstStart = firstStart ?? startsAt.Value;

                if (best is not null && candidateFirstStart > best.StartsAt)
                {
                    continue;
                }

                if (best is not null && candidateFirstStart == best.StartsAt &&
                    endsAt.AddMinutes(remainingDuration) >= best.EstimatedEndAt)
                {
                    continue;
                }

                scheduledItems.Add(new BookingScheduledItem(
                    option.ServiceId,
                    option.StaffMembershipId,
                    option.ServiceName,
                    startsAt.Value,
                    endsAt,
                    option.DurationMinutes,
                    option.PriceAmount,
                    option.BufferBeforeMinutes,
                    option.BufferAfterMinutes,
                    option.DepositAmountDue));

                Search(serviceIndex + 1, endsAt, candidateFirstStart);
                scheduledItems.RemoveAt(scheduledItems.Count - 1);
            }
        }
    }

    private static DateTime? FindEarliestStart(
        BookingSchedulingOption option,
        DateTime earliestStart,
        DateTime latestStart,
        IReadOnlyList<BookingTimeInterval> bookedIntervals)
    {
        foreach (var workingInterval in option.WorkingIntervals.OrderBy(interval => interval.StartsAt))
        {
            var startsAt = Max(earliestStart, workingInterval.StartsAt.AddMinutes(option.BufferBeforeMinutes));
            var latestStartInInterval = Min(
                latestStart,
                workingInterval.EndsAt.AddMinutes(-option.DurationMinutes - option.BufferAfterMinutes));

            while (startsAt <= latestStartInInterval)
            {
                var busyStart = startsAt.AddMinutes(-option.BufferBeforeMinutes);
                var busyEnd = startsAt.AddMinutes(option.DurationMinutes + option.BufferAfterMinutes);
                var conflict = bookedIntervals
                    .Where(interval => interval.StartsAt < busyEnd && busyStart < interval.EndsAt)
                    .OrderBy(interval => interval.EndsAt)
                    .FirstOrDefault();

                if (conflict is null)
                {
                    return startsAt;
                }

                startsAt = conflict.EndsAt.AddMinutes(option.BufferBeforeMinutes);
            }
        }

        return null;
    }

    private static DateTime Max(DateTime first, DateTime second) => first >= second ? first : second;

    private static DateTime Min(DateTime first, DateTime second) => first <= second ? first : second;
}