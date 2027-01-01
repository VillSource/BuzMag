using FSH.Framework.Core.Exceptions;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.Leave.Contracts.v1.LeavePolicies;
using Villsource.BuzMag.Leave.Data;
using Villsource.BuzMag.Leave.Domain.Identifiers;
using Villsource.BuzMag.Leave.Domain.LeavePolicies;
using Villsource.BuzMag.Leave.Features.v1.Shared;

namespace Villsource.BuzMag.Leave.Features.v1.LeavePolicies;

public sealed class GetLeavePolicyByRefIdQueryHandler(LeaveDbContext dbContext)
    : IQueryHandler<GetLeavePolicyByRefIdQuery, LeavePolicyDto>
{
    public async ValueTask<LeavePolicyDto> Handle(GetLeavePolicyByRefIdQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        string rawRefId = query.RefId?.Trim() ?? string.Empty;
        if (!LeavePolicyRefId.TryFrom(rawRefId, out LeavePolicyRefId refId))
        {
            throw new NotFoundException($"Leave policy '{rawRefId}' was not found.");
        }

        LeavePolicy entity = await dbContext.LeavePolicies
            .AsNoTracking()
            .Include(x => x.EntitlementRules)
            .FirstOrDefaultAsync(x => x.ReferenceId == refId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Leave policy '{refId.Value}' was not found.");

        Dictionary<LeaveTypeId, string> typeRefMap = await LeaveReferenceLookup
            .LoadLeaveTypeRefMapAsync(dbContext, [entity.LeaveTypeId], cancellationToken)
            .ConfigureAwait(false);

        string leaveTypeRefId = typeRefMap.GetValueOrDefault(entity.LeaveTypeId, string.Empty);
        return LeavePolicyMapper.ToDto(entity, leaveTypeRefId);
    }
}
