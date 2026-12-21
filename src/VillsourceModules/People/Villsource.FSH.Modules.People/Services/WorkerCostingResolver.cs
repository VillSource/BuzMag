using Microsoft.EntityFrameworkCore;
using Villsource.FSH.Modules.Organization.Contracts.v1.CostCenters.Queries;
using Villsource.FSH.Modules.People.Contracts.Services;
using Villsource.FSH.Modules.People.Contracts.Services.Dtos;
using Villsource.FSH.Modules.People.Data;
using Mediator;

namespace Villsource.FSH.Modules.People.Services;

public sealed class WorkerCostingResolver(
    PeopleDbContext dbContext,
    ISender mediator) : IWorkerCostingResolver
{
    public async Task<WorkerEffectiveCostingDto?> ResolveWorkerCostAllocationsAsync(
        string workRelationshipRefId,
        DateTimeOffset? asOfUtc = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(workRelationshipRefId))
        {
            return null;
        }

        var utc = (asOfUtc ?? DateTimeOffset.UtcNow).ToUniversalTime();
        var trimmedRef = workRelationshipRefId.Trim();

        var wr = await dbContext.WorkRelationships
            .AsNoTracking()
            .Include(x => x.Person)
            .Include(x => x.PositionAssignments)
            .Include(x => x.CostAllocationSchedules)
                .ThenInclude(s => s.Lines)
            .FirstOrDefaultAsync(x => x.ReferenceId == trimmedRef, cancellationToken)
            .ConfigureAwait(false);

        if (wr is null || wr.Person is null)
        {
            return null;
        }

        var customSchedule = wr.GetCostAllocationAsOf(utc);
        if (customSchedule is not null && customSchedule.Lines.Count > 0)
        {
            var lines = customSchedule.Lines
                .Where(l => !l.IsDeleted)
                .OrderByDescending(l => l.Percentage)
                .ThenBy(l => l.CostCenterCode, StringComparer.Ordinal)
                .Select(l => new EffectiveCostAllocationLineDto(
                    CostCenterRefId: l.CostCenterRefId,
                    CostCenterCode: l.CostCenterCode,
                    Percentage: l.Percentage))
                .ToList();

            return new WorkerEffectiveCostingDto(
                WorkRelationshipRefId: wr.ReferenceId,
                PersonRefId: wr.Person.ReferenceId,
                LegalEntityRefId: wr.LegalEntityRefId,
                WorkerCode: wr.WorkerCode,
                AsOfUtc: utc,
                IsFromCustomSchedule: true,
                SourceScheduleRefId: customSchedule.ReferenceId,
                FallbackPositionRefId: null,
                Allocations: lines);
        }

        var primarySeat = wr.GetPrimaryPositionAsOf(utc);
        if (primarySeat is not null && !string.IsNullOrWhiteSpace(primarySeat.DefaultCostCenterRefId))
        {
            string? ccCode = null;
            try
            {
                var cc = await mediator
                    .Send(new GetCostCenterByRefIdQuery(primarySeat.DefaultCostCenterRefId), cancellationToken)
                    .ConfigureAwait(false);
                ccCode = cc.Code;
            }
#pragma warning disable CA1031 // Best-effort lookup of cost center code; ReferenceId is authoritative
            catch (Exception)
            {
                ccCode = null;
            }
#pragma warning restore CA1031

            return new WorkerEffectiveCostingDto(
                WorkRelationshipRefId: wr.ReferenceId,
                PersonRefId: wr.Person.ReferenceId,
                LegalEntityRefId: wr.LegalEntityRefId,
                WorkerCode: wr.WorkerCode,
                AsOfUtc: utc,
                IsFromCustomSchedule: false,
                SourceScheduleRefId: null,
                FallbackPositionRefId: primarySeat.PositionRefId,
                Allocations:
                [
                    new EffectiveCostAllocationLineDto(
                        CostCenterRefId: primarySeat.DefaultCostCenterRefId,
                        CostCenterCode: ccCode,
                        Percentage: 100.00m)
                ]);
        }

        return new WorkerEffectiveCostingDto(
            WorkRelationshipRefId: wr.ReferenceId,
            PersonRefId: wr.Person.ReferenceId,
            LegalEntityRefId: wr.LegalEntityRefId,
            WorkerCode: wr.WorkerCode,
            AsOfUtc: utc,
            IsFromCustomSchedule: false,
            SourceScheduleRefId: null,
            FallbackPositionRefId: primarySeat?.PositionRefId,
            Allocations: []);
    }
}
