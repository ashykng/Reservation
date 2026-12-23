using backend.Application.Salons.Commands.ManageSalonOperations;
using backend.Application.Salons.Queries.GetSalonCalendar;
using NUnit.Framework;
using Shouldly;

namespace backend.Application.UnitTests.Salons;

public sealed class SalonOperationsValidatorTests
{
    private static readonly DateTime StartsAt = new(2027, 1, 15, 9, 0, 0, DateTimeKind.Utc);

    [Test]
    public void ClosureAndTimeOffRequireOrderedUtcDateRanges()
    {
        var closure = new CreateSalonClosureCommand(
            Guid.NewGuid(), StartsAt, StartsAt.AddHours(1), "Holiday");
        var timeOff = new CreateStaffTimeOffCommand(
            Guid.NewGuid(), Guid.NewGuid(), StartsAt, StartsAt.AddHours(1), "Leave");
        var closureValidator = new CreateSalonClosureCommandValidator();
        var timeOffValidator = new CreateStaffTimeOffCommandValidator();

        closureValidator.Validate(closure).IsValid.ShouldBeTrue();
        timeOffValidator.Validate(timeOff).IsValid.ShouldBeTrue();
        closureValidator.Validate(closure with { EndsAt = StartsAt }).IsValid.ShouldBeFalse();
        timeOffValidator.Validate(timeOff with { StartsAt = DateTime.SpecifyKind(StartsAt, DateTimeKind.Local) })
            .IsValid.ShouldBeFalse();
    }

    [Test]
    public void CalendarRangeMustBeOrderedUtcAndNoLongerThanThirtyOneDays()
    {
        var query = new GetSalonCalendarQuery(
            Guid.NewGuid(), StartsAt, StartsAt.AddDays(1), null);
        var validator = new GetSalonCalendarQueryValidator();

        validator.Validate(query).IsValid.ShouldBeTrue();
        validator.Validate(query with { To = StartsAt.AddDays(32) }).IsValid.ShouldBeFalse();
        validator.Validate(query with { From = DateTime.SpecifyKind(StartsAt, DateTimeKind.Unspecified) })
            .IsValid.ShouldBeFalse();
    }

    [Test]
    public void ActiveServiceRequiresValidUniqueStaffAssignments()
    {
        var staffId = Guid.NewGuid();
        var command = new UpdateSalonServiceCommand(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "Styling",
            null,
            null,
            30,
            100,
            10,
            true,
            [new(staffId, 30, 100)]);
        var validator = new UpdateSalonServiceCommandValidator();

        validator.Validate(command).IsValid.ShouldBeTrue();
        validator.Validate(command with { StaffServices = [] }).IsValid.ShouldBeFalse();
        validator.Validate(command with
        {
            StaffServices = [new(staffId, 30, 100), new(staffId, 20, 50)]
        }).IsValid.ShouldBeFalse();
        validator.Validate(command with { DepositValue = 101 }).IsValid.ShouldBeFalse();
    }
}