using backend.Domain.Entities;
using NUnit.Framework;
using Shouldly;

namespace backend.Domain.UnitTests.Bookings;

public class BookingStatusTests
{
    [Test]
    public void BookingLifecycleContainsOnlyConfirmedCancelledAndExpiredStates()
    {
        Enum.GetValues<BookingStatus>().ShouldBe(
        [
            BookingStatus.Confirmed,
            BookingStatus.Cancelled,
            BookingStatus.Expired
        ]);
    }
}