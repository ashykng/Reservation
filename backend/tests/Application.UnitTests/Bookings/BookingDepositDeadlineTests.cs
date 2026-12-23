using backend.Application.Bookings;
using NUnit.Framework;
using Shouldly;

namespace backend.Application.UnitTests.Bookings;

public class BookingDepositDeadlineTests
{
    private readonly DateTime _createdAt = new(2026, 12, 23, 12, 0, 0, DateTimeKind.Utc);

    [TestCase(29, 0, 5)]
    [TestCase(29, 59, 5)]
    [TestCase(30, 0, 30)]
    [TestCase(30, 1, 30)]
    public void UsesTheExpectedPaymentWindowAtTheThirtyMinuteBoundary(int minutes, int seconds, int expectedTtlMinutes)
    {
        var firstServiceStartsAt = _createdAt.AddMinutes(minutes).AddSeconds(seconds);

        var deadline = BookingDepositDeadline.Calculate(_createdAt, firstServiceStartsAt, 20);

        deadline.ShouldBe(_createdAt.AddMinutes(expectedTtlMinutes));
    }

    [TestCase(0)]
    [TestCase(-1)]
    public void DoesNotSetAPaymentDeadlineWhenNoPositiveDepositIsDue(decimal depositAmountDue)
    {
        var deadline = BookingDepositDeadline.Calculate(_createdAt, _createdAt.AddMinutes(10), depositAmountDue);

        deadline.ShouldBeNull();
    }
}