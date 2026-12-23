namespace backend.Application.Bookings;

public static class BookingDepositDeadline
{
    public static DateTime? Calculate(DateTime createdAt, DateTime firstServiceStartsAt, decimal depositAmountDue)
    {
        if (depositAmountDue <= 0)
        {
            return null;
        }

        var ttl = firstServiceStartsAt - createdAt < TimeSpan.FromMinutes(30)
            ? TimeSpan.FromMinutes(5)
            : TimeSpan.FromMinutes(30);

        return createdAt.Add(ttl);
    }
}