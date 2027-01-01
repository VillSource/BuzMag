using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.Leave.Contracts.v1.LeaveBalances;
using Villsource.BuzMag.Leave.Data;
using Villsource.BuzMag.Leave.Domain.Identifiers;
using Villsource.BuzMag.Leave.Domain.LeaveBalances;
using Villsource.BuzMag.Leave.Domain.ValueObjects;
using Villsource.BuzMag.Leave.Features.v1.Shared;

namespace Villsource.BuzMag.Leave.Features.v1.LeaveBalances;

public sealed class GetLeaveBalancesByEmployeeAndYearQueryHandler(LeaveDbContext dbContext)
    : IQueryHandler<GetLeaveBalancesByEmployeeAndYearQuery, IReadOnlyList<LeaveBalanceDto>>
{
    public async ValueTask<IReadOnlyList<LeaveBalanceDto>> Handle(
        GetLeaveBalancesByEmployeeAndYearQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        if (!EmployeeRefId.TryFrom(query.EmployeeRefId, out EmployeeRefId employeeRefId)
            || !PolicyYear.TryFrom(query.PolicyYear, out PolicyYear policyYear))
        {
            return [];
        }

        List<LeaveBalance> items = await dbContext.LeaveBalances
            .AsNoTracking()
            .Where(x => x.EmployeeRefId == employeeRefId && x.PolicyYear == policyYear)
            .OrderBy(x => x.LeaveTypeId)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        if (items.Count == 0)
        {
            return [];
        }

        List<LeaveTypeId> typeIds = items.Select(x => x.LeaveTypeId).Distinct().ToList();
        Dictionary<LeaveTypeId, string> typeRefMap = await LeaveReferenceLookup
            .LoadLeaveTypeRefMapAsync(dbContext, typeIds, cancellationToken)
            .ConfigureAwait(false);

        return items
            .Select(b => LeaveBalanceMapper.ToDto(b, typeRefMap.GetValueOrDefault(b.LeaveTypeId, string.Empty)))
            .ToList();
    }
}
