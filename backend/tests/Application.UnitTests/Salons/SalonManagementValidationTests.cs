using backend.Application.Salons;
using backend.Application.Salons.Commands.SetMySalonSchedule;
using NUnit.Framework;
using Shouldly;

namespace backend.Application.UnitTests.Salons;

public class SalonManagementValidationTests
{
    [Test]
    public void RejectsOverlappingSalonBusinessHours()
    {
        var hours = new[]
        {
            new SalonBusinessHourInput(1, new TimeOnly(9, 0), new TimeOnly(13, 0)),
            new SalonBusinessHourInput(1, new TimeOnly(12, 0), new TimeOnly(17, 0))
        };

        SalonManagementValidation.AreValidHours(hours).ShouldBeFalse();
    }

    [Test]
    public void AllowsAdjacentStaffWorkingHours()
    {
        var hours = new[]
        {
            new StaffWorkingHourInput(2, new TimeOnly(9, 0), new TimeOnly(12, 0)),
            new StaffWorkingHourInput(2, new TimeOnly(12, 0), new TimeOnly(17, 0))
        };

        SalonManagementValidation.AreValidHours(hours).ShouldBeTrue();
    }

    [Test]
    public void RequiresServicesForBookableStaff()
    {
        var command = new SetMySalonScheduleCommand(
            Guid.NewGuid(),
            true,
            true,
            [new(1, new TimeOnly(9, 0), new TimeOnly(17, 0))],
            []);

        var result = new SetMySalonScheduleCommandValidator().Validate(command);

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(error => error.ErrorMessage.Contains("at least one service", StringComparison.OrdinalIgnoreCase));
    }
}