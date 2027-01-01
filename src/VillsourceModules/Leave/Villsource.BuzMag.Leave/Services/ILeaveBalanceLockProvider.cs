using Villsource.BuzMag.Leave.Domain.Identifiers;
using Villsource.BuzMag.Leave.Domain.ValueObjects;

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

internal static class LeaveBalanceLockProviderExtensions
{
    public static Task<IDisposable> AcquireAsync(
        this ILeaveBalanceLockProvider lockProvider,
        string? tenantId,
        EmployeeRefId employeeRefId,
        LeaveTypeId leaveTypeId,
        PolicyYear policyYear,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(lockProvider);

        return lockProvider.AcquireAsync(
            tenantId,
            employeeRefId.Value,
            leaveTypeId.Value,
            policyYear.Value,
            cancellationToken);
    }
}
