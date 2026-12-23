using backend.Application.Bookings;
using NUnit.Framework;
using Shouldly;

namespace backend.Application.UnitTests.Bookings;

public class BookingScheduleCalculatorTests
{
    private readonly BookingScheduleCalculator _calculator = new();
    private readonly DateTime _dayStart = new(2026, 12, 24, 9, 0, 0, DateTimeKind.Utc);
    private readonly Guid _serviceOne = Guid.NewGuid();
    private readonly Guid _serviceTwo = Guid.NewGuid();
    private readonly Guid _staffOne = Guid.NewGuid();
    private readonly Guid _staffTwo = Guid.NewGuid();

    [Test]
    public void FindsEarliestStartAndSchedulesServicesSequentially()
    {
        var options = new[]
        {
            Option(_serviceOne, _staffOne, 60, booked: [Interval(_dayStart, _dayStart.AddHours(1))]),
            Option(_serviceTwo, _staffTwo, 30)
        };

        var result = _calculator.FindEarliestSlot(
            [new(_serviceOne), new(_serviceTwo)],
            options,
            _dayStart,
            _dayStart.AddHours(8));

        result.ShouldNotBeNull();
        result.StartsAt.ShouldBe(_dayStart.AddHours(1));
        result.Items[1].StartsAt.ShouldBe(result.Items[0].EndsAt);
        result.EstimatedEndAt.ShouldBe(_dayStart.AddHours(2.5));
    }

    [Test]
    public void ChoosesStaffWithEarlierAvailabilityWhenNoStaffWasRequested()
    {
        var options = new[]
        {
            Option(_serviceOne, _staffOne, 30, booked: [Interval(_dayStart, _dayStart.AddHours(1))]),
            Option(_serviceOne, _staffTwo, 30)
        };

        var result = _calculator.FindEarliestSlot(
            [new(_serviceOne)],
            options,
            _dayStart,
            _dayStart.AddHours(8));

        result.ShouldNotBeNull();
        result.StartsAt.ShouldBe(_dayStart);
        result.Items[0].StaffMembershipId.ShouldBe(_staffTwo);
    }

    [Test]
    public void HonorsExplicitStaffSelection()
    {
        var options = new[]
        {
            Option(_serviceOne, _staffOne, 30),
            Option(_serviceOne, _staffTwo, 30)
        };

        var result = _calculator.FindEarliestSlot(
            [new(_serviceOne, _staffTwo)],
            options,
            _dayStart,
            _dayStart.AddHours(8));

        result.ShouldNotBeNull();
        result.Items[0].StaffMembershipId.ShouldBe(_staffTwo);
    }

    [Test]
    public void AppliesBuffersAndTreatsAdjacentRangesAsAvailable()
    {
        var options = new[]
        {
            Option(
                _serviceOne,
                _staffOne,
                30,
                bufferBefore: 5,
                bufferAfter: 10,
                booked: [Interval(_dayStart, _dayStart.AddMinutes(10))])
        };

        var result = _calculator.FindEarliestSlot(
            [new(_serviceOne)],
            options,
            _dayStart,
            _dayStart.AddHours(8));

        result.ShouldNotBeNull();
        result.StartsAt.ShouldBe(_dayStart.AddMinutes(15));
    }

    [Test]
    public void ReturnsNoSlotWhenTheSelectedStaffCannotFitTheService()
    {
        var option = Option(_serviceOne, _staffOne, 60) with
        {
            WorkingIntervals = [Interval(_dayStart, _dayStart.AddMinutes(30))]
        };

        var result = _calculator.FindEarliestSlot(
            [new(_serviceOne)],
            [option],
            _dayStart,
            _dayStart.AddHours(8));

        result.ShouldBeNull();
    }

    private BookingSchedulingOption Option(
        Guid serviceId,
        Guid staffId,
        int duration,
        int bufferBefore = 0,
        int bufferAfter = 0,
        IReadOnlyList<BookingTimeInterval>? booked = null)
    {
        return new BookingSchedulingOption(
            serviceId,
            staffId,
            "Test service",
            duration,
            100,
            bufferBefore,
            bufferAfter,
            20,
            [Interval(_dayStart, _dayStart.AddHours(8))],
            booked ?? []);
    }

    private static BookingTimeInterval Interval(DateTime startsAt, DateTime endsAt) => new(startsAt, endsAt);
}