using Mediator;
using Villsource.BuzMag.Leave.Contracts.v1.LeaveTypes;
using Villsource.BuzMag.Leave.Data;
using Villsource.BuzMag.Leave.Domain.LeaveTypes;
using Villsource.BuzMag.Leave.Features.v1.Shared;

namespace Villsource.BuzMag.Leave.Features.v1.LeaveTypes;

public sealed class GetLeaveTypeByRefIdQueryHandler(LeaveDbContext dbContext)
    : IQueryHandler<GetLeaveTypeByRefIdQuery, LeaveTypeDto>
{
    public async ValueTask<LeaveTypeDto> Handle(GetLeaveTypeByRefIdQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        LeaveType entity = await LeaveReferenceLookup
            .RequireLeaveTypeAsync(dbContext, query.RefId, cancellationToken)
            .ConfigureAwait(false);

        return LeaveTypeMapper.ToDto(entity);
    }
}
