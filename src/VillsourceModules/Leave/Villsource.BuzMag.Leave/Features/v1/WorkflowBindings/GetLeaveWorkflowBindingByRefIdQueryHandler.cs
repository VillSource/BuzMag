using FSH.Framework.Core.Exceptions;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.Leave.Contracts.v1.WorkflowBindings;
using Villsource.BuzMag.Leave.Data;
using Villsource.BuzMag.Leave.Domain.Identifiers;
using Villsource.BuzMag.Leave.Domain.Workflows;
using Villsource.BuzMag.Leave.Features.v1.Shared;

namespace Villsource.BuzMag.Leave.Features.v1.WorkflowBindings;

public sealed class GetLeaveWorkflowBindingByRefIdQueryHandler(LeaveDbContext dbContext)
    : IQueryHandler<GetLeaveWorkflowBindingByRefIdQuery, LeaveWorkflowBindingDto>
{
    public async ValueTask<LeaveWorkflowBindingDto> Handle(
        GetLeaveWorkflowBindingByRefIdQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        string trimmedRefId = query.RefId?.Trim() ?? string.Empty;
        if (!LeaveWorkflowBindingRefId.TryFrom(trimmedRefId, out LeaveWorkflowBindingRefId bindingRefId))
        {
            throw new NotFoundException($"Leave workflow binding '{trimmedRefId}' was not found.");
        }

        LeaveWorkflowBinding entity = await dbContext.LeaveWorkflowBindings
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.ReferenceId == bindingRefId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Leave workflow binding '{bindingRefId.Value}' was not found.");

        string? leaveTypeRefId = null;
        if (entity.LeaveTypeId.HasValue)
        {
            Dictionary<LeaveTypeId, string> typeRefMap = await LeaveReferenceLookup
                .LoadLeaveTypeRefMapAsync(dbContext, [entity.LeaveTypeId.Value], cancellationToken)
                .ConfigureAwait(false);
            leaveTypeRefId = typeRefMap.GetValueOrDefault(entity.LeaveTypeId.Value);
        }

        return WorkflowBindingMapper.ToDto(entity, leaveTypeRefId);
    }
}
