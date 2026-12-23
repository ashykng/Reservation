using backend.Application.Salons;
using backend.Application.Salons.Commands.AddSalonStaff;
using backend.Application.Salons.Commands.CreateSalon;
using backend.Application.Salons.Commands.CreateSalonService;
using backend.Application.Salons.Commands.SetMySalonSchedule;
using backend.Application.Salons.Commands.UpdateSalonSetup;
using NUnit.Framework;
using Shouldly;

namespace backend.Application.UnitTests.Salons;

public class SalonCommandValidatorTests
{
    private static readonly IReadOnlyList<SalonBusinessHourInput> BusinessHours =
        [new(1, new TimeOnly(9, 0), new TimeOnly(17, 0))];

    private static readonly IReadOnlyList<StaffWorkingHourInput> WorkingHours =
        [new(1, new TimeOnly(9, 0), new TimeOnly(17, 0))];

    [Test]
    public void CreateSalonAcceptsValidSetupAndRejectsInvalidSlugTimezoneAndHours()
    {
        var validator = new CreateSalonCommandValidator();
        var command = CreateSalonCommand();

        validator.Validate(command).IsValid.ShouldBeTrue();
        validator.Validate(command with { Slug = "Invalid Slug" }).IsValid.ShouldBeFalse();
        validator.Validate(command with { Timezone = "Not/A-Timezone" }).IsValid.ShouldBeFalse();
        validator.Validate(command with
        {
            BusinessHours =
            [
                new(1, new TimeOnly(9, 0), new TimeOnly(13, 0)),
                new(1, new TimeOnly(12, 0), new TimeOnly(17, 0))
            ]
        }).IsValid.ShouldBeFalse();
    }

    [Test]
    public void AddStaffRejectsOwnerPositionAndMissingWorkingHours()
    {
        var validator = new AddSalonStaffCommandValidator();
        var command = new AddSalonStaffCommand(
            Guid.NewGuid(),
            "staff@example.com",
            "Stylist",
            null,
            "Stylist",
            null,
            false,
            null,
            null,
            null,
            true,
            true,
            WorkingHours);

        validator.Validate(command).IsValid.ShouldBeTrue();
        validator.Validate(command with { PositionName = " owner " }).IsValid.ShouldBeFalse();
        validator.Validate(command with { WorkingHours = [] }).IsValid.ShouldBeFalse();
    }

    [Test]
    public void CreateServiceRequiresValidDepositAndUniqueStaffAssignments()
    {
        var staffId = Guid.NewGuid();
        var command = new CreateSalonServiceCommand(
            Guid.NewGuid(),
            "Hair styling",
            null,
            "Hair",
            60,
            100,
            20,
            [new(staffId, 60, 100)]);
        var validator = new CreateSalonServiceCommandValidator();

        validator.Validate(command).IsValid.ShouldBeTrue();
        validator.Validate(command with { DepositValue = 101 }).IsValid.ShouldBeFalse();
        validator.Validate(command with
        {
            StaffServices = [new(staffId, 60, 100), new(staffId, 30, 50)]
        }).IsValid.ShouldBeFalse();
        validator.Validate(command with
        {
            StaffServices = [new(Guid.Empty, 60, 100)]
        }).IsValid.ShouldBeFalse();
    }

    [Test]
    public void BookableStaffMustOfferUniqueServicesWithValidDurationsAndPrices()
    {
        var serviceId = Guid.NewGuid();
        var command = new SetMySalonScheduleCommand(
            Guid.NewGuid(),
            true,
            true,
            WorkingHours,
            [new(serviceId, 30, 100)]);
        var validator = new SetMySalonScheduleCommandValidator();

        validator.Validate(command).IsValid.ShouldBeTrue();
        validator.Validate(command with { Offerings = [] }).IsValid.ShouldBeFalse();
        validator.Validate(command with
        {
            Offerings = [new(serviceId, 30, 100), new(serviceId, 15, 50)]
        }).IsValid.ShouldBeFalse();
        validator.Validate(command with { Offerings = [new(Guid.NewGuid(), 0, -1)] }).IsValid.ShouldBeFalse();
    }

    [Test]
    public void UpdateSalonSetupRejectsInvalidCurrencyAndBusinessHours()
    {
        var validator = new UpdateSalonSetupCommandValidator();
        var command = new UpdateSalonSetupCommand(
            Guid.NewGuid(),
            "Salon",
            "salon-name",
            "UTC",
            "USD",
            null,
            null,
            null,
            null,
            null,
            null,
            true,
            true,
            0,
            0,
            30,
            0,
            true,
            BusinessHours);

        validator.Validate(command).IsValid.ShouldBeTrue();
        validator.Validate(command with { Currency = "US" }).IsValid.ShouldBeFalse();
        validator.Validate(command with
        {
            BusinessHours = [new(7, new TimeOnly(9, 0), new TimeOnly(17, 0))]
        }).IsValid.ShouldBeFalse();
    }

    private static CreateSalonCommand CreateSalonCommand() => new(
        "Salon",
        "salon-name",
        "UTC",
        "USD",
        null,
        null,
        null,
        null,
        null,
        null,
        null,
        true,
        0,
        0,
        30,
        0,
        true,
        BusinessHours);
}