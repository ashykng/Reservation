using backend.Application.Bookings;

namespace backend.Application.Bookings.Queries.FindBookingAvailability;

public sealed record FindBookingAvailabilityQuery(
    Guid SalonId,
    IReadOnlyList<BookingServiceSelection> Services) : IRequest<BookingAvailability?>;

public sealed class FindBookingAvailabilityQueryValidator : AbstractValidator<FindBookingAvailabilityQuery>
{
    public FindBookingAvailabilityQueryValidator()
    {
        RuleFor(query => query.SalonId).NotEmpty();
        RuleFor(query => query.Services)
            .Cascade(CascadeMode.Stop)
            .NotNull()
            .NotEmpty()
            .Must(services => services.Count <= 8)
            .WithMessage("Select no more than eight services.")
            .Must(services => services.Select(service => service.ServiceId).Distinct().Count() == services.Count)
            .WithMessage("A service cannot be selected more than once.");
        RuleForEach(query => query.Services).ChildRules(service =>
        {
            service.RuleFor(item => item.ServiceId).NotEmpty();
        });
    }
}

public sealed class FindBookingAvailabilityQueryHandler(BookingScheduleService scheduleService)
    : IRequestHandler<FindBookingAvailabilityQuery, BookingAvailability?>
{
    public Task<BookingAvailability?> Handle(FindBookingAvailabilityQuery request, CancellationToken cancellationToken)
    {
        return scheduleService.FindEarliestAsync(request.SalonId, request.Services, cancellationToken);
    }
}