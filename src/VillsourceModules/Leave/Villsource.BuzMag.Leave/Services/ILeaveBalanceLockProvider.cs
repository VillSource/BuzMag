namespace Villsource.BuzMag.Leave.Services;

public interface ILeaveBalanceLockProvider
{
    Task<IDisposable> AcquireAsync(
        string? tenantId,
        string employeeRefId,
        Guid leaveTypeId,
        int policyYear,
        CancellationToken cancellationToken = default);
}
