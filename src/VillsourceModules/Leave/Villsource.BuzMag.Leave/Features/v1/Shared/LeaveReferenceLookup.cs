using System.Net;
using FSH.Framework.Core.Exceptions;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.Leave.Data;
using Villsource.BuzMag.Leave.Domain.Identifiers;
using Villsource.BuzMag.Leave.Domain.LeaveTypes;

namespace Villsource.BuzMag.Leave.Features.v1.Shared;

internal static class LeaveReferenceLookup
{
    public static async Task<LeaveTypeId?> FindLeaveTypeIdAsync(
        LeaveDbContext dbContext,
        string rawLeaveTypeRefId,
        CancellationToken cancellationToken)
    {
        if (!LeaveTypeRefId.TryFrom(rawLeaveTypeRefId, out LeaveTypeRefId leaveTypeRefId))
        {
            return null;
        }

        return await dbContext.LeaveTypes
            .AsNoTracking()
            .Where(x => x.ReferenceId == leaveTypeRefId)
            .Select(x => (LeaveTypeId?)x.Id)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public static async Task<LeaveType> RequireLeaveTypeAsync(
        LeaveDbContext dbContext,
        string rawLeaveTypeRefId,
        CancellationToken cancellationToken)
    {
        string trimmed = rawLeaveTypeRefId?.Trim() ?? string.Empty;
        if (!LeaveTypeRefId.TryFrom(trimmed, out LeaveTypeRefId leaveTypeRefId))
        {
            throw new NotFoundException($"Leave type '{trimmed}' was not found.");
        }

        return await dbContext.LeaveTypes
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.ReferenceId == leaveTypeRefId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Leave type '{trimmed}' was not found.");
    }

    public static async Task<LeaveType> RequireActiveLeaveTypeAsync(
        LeaveDbContext dbContext,
        string rawLeaveTypeRefId,
        CancellationToken cancellationToken)
    {
        LeaveType leaveType = await RequireLeaveTypeAsync(dbContext, rawLeaveTypeRefId, cancellationToken)
            .ConfigureAwait(false);

        if (!leaveType.IsActive)
        {
            throw new CustomException(
                $"Leave type '{leaveType.Code.Value}' is inactive.",
                [],
                HttpStatusCode.UnprocessableEntity);
        }

        return leaveType;
    }

    public static async Task<Dictionary<LeaveTypeId, string>> LoadLeaveTypeRefMapAsync(
        LeaveDbContext dbContext,
        IReadOnlyCollection<LeaveTypeId> leaveTypeIds,
        CancellationToken cancellationToken)
    {
        if (leaveTypeIds.Count == 0)
        {
            return [];
        }

        var rows = await dbContext.LeaveTypes
            .AsNoTracking()
            .Where(x => leaveTypeIds.Contains(x.Id))
            .Select(x => new { x.Id, x.ReferenceId })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return rows.ToDictionary(x => x.Id, x => x.ReferenceId.Value);
    }

    public static async Task<Dictionary<LeaveRequestId, string>> LoadLeaveRequestRefMapAsync(
        LeaveDbContext dbContext,
        IReadOnlyCollection<LeaveRequestId> leaveRequestIds,
        CancellationToken cancellationToken)
    {
        if (leaveRequestIds.Count == 0)
        {
            return [];
        }

        var rows = await dbContext.LeaveRequests
            .AsNoTracking()
            .Where(x => leaveRequestIds.Contains(x.Id))
            .Select(x => new { x.Id, x.ReferenceId })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return rows.ToDictionary(x => x.Id, x => x.ReferenceId.Value);
    }
}
