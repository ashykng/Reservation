using backend.Application.Common.Interfaces;
using backend.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace backend.Infrastructure;

public sealed class BookingConcurrencyLock(ApplicationDbContext context) : IBookingConcurrencyLock
{
    public Task AcquireSalonLockAsync(Guid salonId, CancellationToken cancellationToken)
    {
        return context.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_advisory_xact_lock(hashtextextended({salonId.ToString()}, 0))",
            cancellationToken);
    }
}