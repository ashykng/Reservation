using backend.Application.Common.Behaviours;
using backend.Application.Common.Interfaces;
using backend.Application.Bookings;
using backend.Application.Bookings.Queries.FindBookingAvailability;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;

namespace backend.Application.UnitTests.Common.Behaviours;

public class RequestLoggerTests
{
    private Mock<ILogger<FindBookingAvailabilityQuery>> _logger = null!;
    private Mock<IUser> _user = null!;
    private Mock<IIdentityService> _identityService = null!;

    [SetUp]
    public void Setup()
    {
        _logger = new Mock<ILogger<FindBookingAvailabilityQuery>>();
        _user = new Mock<IUser>();
        _identityService = new Mock<IIdentityService>();
    }

    [Test]
    public async Task ShouldCallGetUserNameAsyncOnceIfAuthenticated()
    {
        _user.Setup(x => x.Id).Returns(Guid.NewGuid().ToString());

        var requestLogger = new LoggingBehaviour<FindBookingAvailabilityQuery>(_logger.Object, _user.Object, _identityService.Object);

        await requestLogger.Process(
            new FindBookingAvailabilityQuery(Guid.NewGuid(), [new BookingServiceSelection(Guid.NewGuid())]),
            new CancellationToken());

        _identityService.Verify(i => i.GetUserNameAsync(It.IsAny<string>()), Times.Once);
    }

    [Test]
    public async Task ShouldNotCallGetUserNameAsyncOnceIfUnauthenticated()
    {
        var requestLogger = new LoggingBehaviour<FindBookingAvailabilityQuery>(_logger.Object, _user.Object, _identityService.Object);

        await requestLogger.Process(
            new FindBookingAvailabilityQuery(Guid.NewGuid(), [new BookingServiceSelection(Guid.NewGuid())]),
            new CancellationToken());

        _identityService.Verify(i => i.GetUserNameAsync(It.IsAny<string>()), Times.Never);
    }
}
