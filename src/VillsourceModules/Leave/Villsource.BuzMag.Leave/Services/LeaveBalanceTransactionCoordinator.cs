using System.Net;
using FSH.Framework.Core.Exceptions;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.Leave.Data;
using Villsource.BuzMag.Leave.Domain.Identifiers;
using Villsource.BuzMag.Leave.Domain.Requests;
using Villsource.BuzMag.Leave.Domain.ValueObjects;

namespace Villsource.BuzMag.Leave.Services;

public interface ILeaveBalanceTransactionCoordinator
{
    Task<TResult> ExecuteForRequestAsync<TResult>(
        string rawRequestRefId,
        bool includeDays,
        Func<LeaveRequest, string?, CancellationToken, Task<TResult>> action,
        CancellationToken cancellationToken = default);

    Task<IDisposable> AcquireBalanceLockAsync(
        EmployeeRefId employeeRefId,
        LeaveTypeId leaveTypeId,
        PolicyYear policyYear,
        CancellationToken cancellationToken = default);

    Task SaveChangesWithConcurrencyGuardAsync(CancellationToken cancellationToken = default);
}

public sealed class LeaveBalanceTransactionCoordinator(
    LeaveDbContext dbContext,
    ILeaveBalanceLockProvider balanceLockProvider) : ILeaveBalanceTransactionCoordinator
{
    public async Task<TResult> ExecuteForRequestAsync<TResult>(
        string rawRequestRefId,
        bool includeDays,
        Func<LeaveRequest, string?, CancellationToken, Task<TResult>> action,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(action);

        string trimmedRefId = rawRequestRefId?.Trim() ?? string.Empty;
        RequestLockKey lockKey = await LoadLockKeyAsync(trimmedRefId, cancellationToken).ConfigureAwait(false);

        string? tenantId = dbContext.TenantInfo?.Id;
        using IDisposable balanceLock = await balanceLockProvider
            .AcquireAsync(tenantId, lockKey.EmployeeRefId, lockKey.LeaveTypeId, lockKey.PolicyYear, cancellationToken)
            .ConfigureAwait(false);

        LeaveRequest request = await LoadRequestForUpdateAsync(lockKey.Id, trimmedRefId, includeDays, cancellationToken)
            .ConfigureAwait(false);
        EnsureLockKeyUnchanged(request, lockKey);

        return await action(request, tenantId, cancellationToken).ConfigureAwait(false);
    }

    private async Task<RequestLockKey> LoadLockKeyAsync(string trimmedRefId, CancellationToken cancellationToken)
    {
        if (!LeaveRequestRefId.TryFrom(trimmedRefId, out LeaveRequestRefId requestRefId))
        {
            throw new NotFoundException($"Leave request '{trimmedRefId}' was not found.");
        }

        return await dbContext.LeaveRequests
            .AsNoTracking()
            .Where(x => x.ReferenceId == requestRefId)
            .Select(x => new RequestLockKey(x.Id, x.EmployeeRefId, x.LeaveTypeId, x.PolicyYear))
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Leave request '{trimmedRefId}' was not found.");
    }

    private async Task<LeaveRequest> LoadRequestForUpdateAsync(
        LeaveRequestId requestId,
        string trimmedRefId,
        bool includeDays,
        CancellationToken cancellationToken)
    {
        IQueryable<LeaveRequest> query = includeDays
            ? dbContext.LeaveRequests.Include(x => x.Days)
            : dbContext.LeaveRequests;

        return await query
            .FirstOrDefaultAsync(x => x.Id == requestId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Leave request '{trimmedRefId}' was not found.");
    }

    private static void EnsureLockKeyUnchanged(LeaveRequest request, RequestLockKey lockKey)
    {
        if (request.EmployeeRefId != lockKey.EmployeeRefId
            || request.LeaveTypeId != lockKey.LeaveTypeId
            || request.PolicyYear != lockKey.PolicyYear)
        {
            throw new CustomException(
                "Leave request was modified concurrently. Please retry.",
                [],
                HttpStatusCode.Conflict);
        }
    }

    private sealed record RequestLockKey(
        LeaveRequestId Id,
        EmployeeRefId EmployeeRefId,
        LeaveTypeId LeaveTypeId,
        PolicyYear PolicyYear);

    public Task<IDisposable> AcquireBalanceLockAsync(
        EmployeeRefId employeeRefId,
        LeaveTypeId leaveTypeId,
        PolicyYear policyYear,
        CancellationToken cancellationToken = default)
    {
        return balanceLockProvider.AcquireAsync(
            dbContext.TenantInfo?.Id,
            employeeRefId,
            leaveTypeId,
            policyYear,
            cancellationToken);
    }

    public async Task SaveChangesWithConcurrencyGuardAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new CustomException(
                "Concurrent balance update detected. Please retry.",
                [],
                HttpStatusCode.Conflict);
        }
    }
}
