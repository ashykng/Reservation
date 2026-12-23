using backend.Application.Bookings;
using backend.Application.Bookings.Commands.CancelBooking;
using backend.Application.Bookings.Commands.CreateBooking;
using backend.Application.Bookings.Commands.RegisterBookingPayment;
using backend.Application.Bookings.Queries.FindBookingAvailability;
using NUnit.Framework;
using Shouldly;

namespace backend.Application.UnitTests.Bookings;

public class BookingCommandValidatorTests
{
    [TestCase(1, true)]
    [TestCase(8, true)]
    [TestCase(9, false)]
    public void CreateBookingAllowsOneToEightDistinctServices(int serviceCount, bool expectedValid)
    {
        var command = CreateBookingCommand(Enumerable.Range(0, serviceCount)
            .Select(_ => new BookingServiceSelection(Guid.NewGuid()))
            .ToArray());

        new CreateBookingCommandValidator().Validate(command).IsValid.ShouldBe(expectedValid);
    }

    [Test]
    public void CreateBookingRejectsDuplicateServicesAndEmptyServiceIds()
    {
        var duplicateServiceId = Guid.NewGuid();
        var duplicateResult = new CreateBookingCommandValidator().Validate(
            CreateBookingCommand([new(duplicateServiceId), new(duplicateServiceId)]));
        var emptyIdResult = new CreateBookingCommandValidator().Validate(
            CreateBookingCommand([new(Guid.Empty)]));

        duplicateResult.IsValid.ShouldBeFalse();
        duplicateResult.Errors.ShouldContain(error => error.PropertyName == "Services");
        emptyIdResult.IsValid.ShouldBeFalse();
        emptyIdResult.Errors.ShouldContain(error => error.PropertyName.Contains("ServiceId", StringComparison.Ordinal));
    }

    [Test]
    public void AvailabilityQueryAppliesTheSameServiceSelectionRules()
    {
        var serviceId = Guid.NewGuid();
        var validator = new FindBookingAvailabilityQueryValidator();

        validator.Validate(new FindBookingAvailabilityQuery(Guid.NewGuid(), [new(serviceId), new(serviceId)]))
            .IsValid.ShouldBeFalse();
        validator.Validate(new FindBookingAvailabilityQuery(Guid.Empty, [new(Guid.NewGuid())]))
            .IsValid.ShouldBeFalse();
    }

    [Test]
    public void CancelBookingRequiresVerificationFields()
    {
        var command = new CancelBookingCommand(Guid.Empty, Guid.Empty, "", "", null);

        var result = new CancelBookingCommandValidator().Validate(command);

        result.IsValid.ShouldBeFalse();
        result.Errors.Select(error => error.PropertyName).ShouldContain("SalonId");
        result.Errors.Select(error => error.PropertyName).ShouldContain("BookingId");
        result.Errors.Select(error => error.PropertyName).ShouldContain("BookingCode");
        result.Errors.Select(error => error.PropertyName).ShouldContain("CustomerPhone");
    }

    [Test]
    public void RegisterPaymentRejectsNonPositiveAmountsAndNonUtcTimestamps()
    {
        var validator = new RegisterBookingPaymentCommandValidator();
        var command = new RegisterBookingPaymentCommand(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "manual",
            null,
            "idempotency-key",
            10,
            "USD",
            new DateTime(2026, 12, 24, 9, 0, 0, DateTimeKind.Utc));

        validator.Validate(command with { Amount = 0 }).IsValid.ShouldBeFalse();
        validator.Validate(command with { PaidAt = DateTime.SpecifyKind(command.PaidAt, DateTimeKind.Local) })
            .IsValid.ShouldBeFalse();
    }

    private static CreateBookingCommand CreateBookingCommand(IReadOnlyList<BookingServiceSelection> services) =>
        new(Guid.NewGuid(), "Customer", "+10000000000", null, services, null);
}