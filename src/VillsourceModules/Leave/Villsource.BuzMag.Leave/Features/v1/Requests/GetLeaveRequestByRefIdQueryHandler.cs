using FSH.Framework.Core.Exceptions;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.Leave.Contracts.v1.Requests;
using Villsource.BuzMag.Leave.Data;
using Villsource.BuzMag.Leave.Domain.Identifiers;
using Villsource.BuzMag.Leave.Domain.Requests;
using Villsource.BuzMag.Leave.Features.v1.Shared;

namespace Villsource.BuzMag.Leave.Features.v1.Requests;

public sealed class GetLeaveRequestByRefIdQueryHandler(LeaveDbContext dbContext)
    : IQueryHandler<GetLeaveRequestByRefIdQuery, LeaveRequestDto>
{
    public async ValueTask<LeaveRequestDto> Handle(GetLeaveRequestByRefIdQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        string trimmedRefId = query.RefId?.Trim() ?? string.Empty;
        if (!LeaveRequestRefId.TryFrom(trimmedRefId, out LeaveRequestRefId requestRefId))
        {
            throw new NotFoundException($"Leave request '{trimmedRefId}' was not found.");
        }

        LeaveRequest entity = await dbContext.LeaveRequests
            .AsNoTracking()
            .Include(x => x.Days)
            .FirstOrDefaultAsync(x => x.ReferenceId == requestRefId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Leave request '{requestRefId.Value}' was not found.");

        Dictionary<LeaveTypeId, string> typeRefMap = await LeaveReferenceLookup
            .LoadLeaveTypeRefMapAsync(dbContext, [entity.LeaveTypeId], cancellationToken)
            .ConfigureAwait(false);

        return LeaveRequestMapper.ToDto(entity, typeRefMap.GetValueOrDefault(entity.LeaveTypeId, string.Empty));
    }
}
