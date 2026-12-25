using System.Collections.Concurrent;

namespace Villsource.BuzMag.Leave.Services;

public sealed class LeaveBalanceLockProvider : ILeaveBalanceLockProvider
{
    private readonly ConcurrentDictionary<string, SemaphoreSlim> _locks = new(StringComparer.Ordinal);

    public async Task<IDisposable> AcquireAsync(
        string? tenantId,
        string employeeRefId,
        Guid leaveTypeId,
        int policyYear,
        CancellationToken cancellationToken = default)
    {
        string key = $"{tenantId ?? "default"}:{employeeRefId}:{leaveTypeId}:{policyYear}";
        SemaphoreSlim semaphore = _locks.GetOrAdd(key, static _ => new SemaphoreSlim(1, 1));
        await semaphore.WaitAsync(cancellationToken).ConfigureAwait(false);
        return new LockReleaser(semaphore);
    }

    private sealed class LockReleaser(SemaphoreSlim semaphore) : IDisposable
    {
#pragma warning disable CA2213 // Shared semaphore is owned by LeaveBalanceLockProvider; Dispose only releases the held slot.
        private SemaphoreSlim? _semaphore = semaphore;
#pragma warning restore CA2213

        public void Dispose()
        {
            SemaphoreSlim? current = Interlocked.Exchange(ref _semaphore, null);
            current?.Release();
        }
    }
}
