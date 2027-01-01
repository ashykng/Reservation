using backend.Application.Bookings;
using NUnit.Framework;
using Shouldly;

namespace backend.Application.UnitTests.Bookings;

public class BookingScheduleCalculatorEdgeCaseTests
{
    private readonly BookingScheduleCalculator _calculator = new();
    private readonly DateTime _dayStart = new(2026, 12, 24, 9, 0, 0, DateTimeKind.Utc);
    private readonly Guid _firstService = Guid.Parse("00000000-0000-0000-0000-000000000001");
    private readonly Guid _secondService = Guid.Parse("00000000-0000-0000-0000-000000000002");
    private readonly Guid _firstStaff = Guid.Parse("00000000-0000-0000-0000-000000000011");
    private readonly Guid _secondStaff = Guid.Parse("00000000-0000-0000-0000-000000000012");

    [Test]
    public void ReturnsNullForEmptyServiceSelectionOrReversedWindow()
    {
        var option = CreateOption(_firstService, _firstStaff, 30);

        _calculator.FindEarliestSlot([], [option], _dayStart, _dayStart.AddHours(1)).ShouldBeNull();
        _calculator.FindEarliestSlot(
            [new(_firstService)],
            [option],
            _dayStart.AddHours(1),
            _dayStart).ShouldBeNull();
    }

    [Test]
    public void ChoosesTheShortestCompletionWhenAssignmentsHaveTheSameStart()
    {
        var slower = CreateOption(_firstService, _firstStaff, 60);
        var faster = CreateOption(_firstService, _secondStaff, 30);

        var result = _calculator.FindEarliestSlot(
            [new(_firstService)],
            [slower, faster],
            _dayStart,
            _dayStart.AddHours(2));

        result.ShouldNotBeNull();
        result.StartsAt.ShouldBe(_dayStart);
        result.EstimatedEndAt.ShouldBe(_dayStart.AddMinutes(30));
        result.Items[0].StaffMembershipId.ShouldBe(_secondStaff);
    }

    [Test]
    public void SchedulesEachSelectedServiceInOrderEvenWhenDifferentStaffCanWorkInParallel()
    {
        var firstOption = CreateOption(_firstService, _firstStaff, 30);
        var secondOption = CreateOption(_secondService, _secondStaff, 20);

        var result = _calculator.FindEarliestSlot(
            [new(_firstService), new(_secondService)],
            [firstOption, secondOption],
            _dayStart,
            _dayStart.AddHours(2));

        result.ShouldNotBeNull();
        result.Items[0].StartsAt.ShouldBe(_dayStart);
        result.Items[1].StartsAt.ShouldBe(result.Items[0].EndsAt);
        result.EstimatedEndAt.ShouldBe(_dayStart.AddMinutes(50));
    }

    [Test]
    public void RespectsPriorAndNextServiceBuffersForTheSameStaffMember()
    {
        var firstOption = CreateOption(_firstService, _firstStaff, 30, bufferAfter: 10);
        var secondOption = CreateOption(_secondService, _firstStaff, 15, bufferBefore: 5);

        var result = _calculator.FindEarliestSlot(
            [new(_firstService), new(_secondService)],
            [firstOption, secondOption],
            _dayStart,
            _dayStart.AddHours(2));

        result.ShouldNotBeNull();
        result.Items[1].StartsAt.ShouldBe(result.Items[0].EndsAt.AddMinutes(15));
    }

    [Test]
    public void TreatsBookedIntervalsAsHalfOpen()
    {
        var option = CreateOption(
            _firstService,
            _firstStaff,
            30,
            booked: [new(_dayStart.AddMinutes(-30), _dayStart)]);

        var result = _calculator.FindEarliestSlot(
            [new(_firstService)],
            [option],
            _dayStart,
            _dayStart.AddHours(1));

        result.ShouldNotBeNull();
        result.StartsAt.ShouldBe(_dayStart);
    }

    [Test]
    public void MovesToTheNextWorkingIntervalWhenServiceDoesNotFitInTheFirstOne()
    {
        var option = CreateOption(_firstService, _firstStaff, 30) with
        {
            WorkingIntervals =
            [
                new(_dayStart, _dayStart.AddMinutes(20)),
                new(_dayStart.AddHours(1), _dayStart.AddHours(2))
            ]
        };

        var result = _calculator.FindEarliestSlot(
            [new(_firstService)],
            [option],
            _dayStart,
            _dayStart.AddHours(2));

        result.ShouldNotBeNull();
        result.StartsAt.ShouldBe(_dayStart.AddHours(1));
    }

    [Test]
    public void DoesNotScheduleWhenAnySelectedServiceHasNoEligibleOption()
    {
        var result = _calculator.FindEarliestSlot(
            [new(_firstService), new(_secondService)],
            [CreateOption(_firstService, _firstStaff, 30)],
            _dayStart,
            _dayStart.AddHours(2));

        result.ShouldBeNull();
    }

    [Test]
    public void SkipsOptionsWithInvalidDurationsOrBuffers()
    {
        var invalidOptions = new[]
        {
            CreateOption(_firstService, _firstStaff, 0),
            CreateOption(_firstService, _secondStaff, 30, bufferBefore: -1)
        };

        var result = _calculator.FindEarliestSlot(
            [new(_firstService)],
            invalidOptions,
            _dayStart,
            _dayStart.AddHours(2));

        result.ShouldBeNull();
    }

    private BookingSchedulingOption CreateOption(
        Guid serviceId,
        Guid staffId,
        int duration,
        int bufferBefore = 0,
        int bufferAfter = 0,
        IReadOnlyList<BookingTimeInterval>? booked = null) =>
        new(
            serviceId,
            staffId,
            "Test service",
            duration,
            100,
            bufferBefore,
            bufferAfter,
            10,
            [new(_dayStart, _dayStart.AddHours(8))],
            booked ?? []);
}