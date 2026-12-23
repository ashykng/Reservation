namespace backend.Application.Bookings.Commands.ExpireUnpaidBookings;

public sealed record ExpireUnpaidBookingsCommand : IRequest<int>;