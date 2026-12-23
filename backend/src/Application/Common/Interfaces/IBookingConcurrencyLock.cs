namespace backend.Application.Common.Interfaces;

public interface IBookingConcurrencyLock
{
    Task AcquireSalonLockAsync(Guid salonId, CancellationToken cancellationToken);
}