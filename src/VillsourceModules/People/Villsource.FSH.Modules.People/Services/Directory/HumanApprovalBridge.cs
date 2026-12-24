using FSH.Framework.Persistence;
using Microsoft.EntityFrameworkCore;
using Villsource.FSH.Modules.Organization.Contracts.Services;
using Villsource.FSH.Modules.Organization.Contracts.Services.Dtos;
using Villsource.FSH.Modules.People.Contracts.Constants;
using Villsource.FSH.Modules.People.Contracts.Services.Dtos;
using Villsource.FSH.Modules.People.Data;
using Villsource.FSH.Modules.People.Services.Directory.Specifications;

namespace Villsource.FSH.Modules.People.Services.Directory;

internal sealed class HumanApprovalBridge(
    PeopleDbContext dbContext,
    IChainOfCommandService chainOfCommandService,
    PersonDirectoryReader personReader,
    PositionIncumbentResolver incumbentResolver)
{
    public async Task<ResolvedHumanApproverDto?> ResolveEffectiveManagerAsync(
        string requesterPersonRefId,
        string? legalEntityRefId,
        string? documentTypeCode,
        bool fallbackToOuManager,
        bool climbToFirstActive,
        DateTimeOffset? asOfUtc,
        CancellationToken cancellationToken)
    {
        var utc = (asOfUtc ?? DateTimeOffset.UtcNow).ToUniversalTime();
        var requesterPos = await ResolveRequesterPrimaryPositionRefAsync(requesterPersonRefId, legalEntityRefId, utc, cancellationToken)
            .ConfigureAwait(false);

        if (requesterPos is null)
        {
            return null;
        }

        var seatResolution = await chainOfCommandService
            .ResolveEffectiveManagerAsync(requesterPos, documentTypeCode, fallbackToOuManager, climbToFirstActive, utc, cancellationToken)
            .ConfigureAwait(false);

        return seatResolution is null
            ? null
            : await HydrateHumanApproverAsync(requesterPos, seatResolution, utc, cancellationToken).ConfigureAwait(false);
    }

    public async Task<ResolvedHumanApproverDto?> ResolveEffectiveManagerByUserIdAsync(
        string requesterUserId,
        string? legalEntityRefId,
        string? documentTypeCode,
        bool fallbackToOuManager,
        bool climbToFirstActive,
        DateTimeOffset? asOfUtc,
        CancellationToken cancellationToken)
    {
        var person = await personReader.GetPersonByUserIdAsync(requesterUserId, asOfUtc, cancellationToken).ConfigureAwait(false);
        if (person is null)
        {
            return null;
        }

        return await ResolveEffectiveManagerAsync(
                person.PersonRefId,
                legalEntityRefId,
                documentTypeCode,
                fallbackToOuManager,
                climbToFirstActive,
                asOfUtc,
                cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<ResolvedHumanApprovalStepDto>> ResolveApprovalChainAsync(
        string requesterPersonRefId,
        string? legalEntityRefId,
        string? documentTypeCode,
        int maxDepth,
        bool fallbackToOuManager,
        DateTimeOffset? asOfUtc,
        CancellationToken cancellationToken)
    {
        var utc = (asOfUtc ?? DateTimeOffset.UtcNow).ToUniversalTime();
        var requesterPos = await ResolveRequesterPrimaryPositionRefAsync(requesterPersonRefId, legalEntityRefId, utc, cancellationToken)
            .ConfigureAwait(false);

        if (requesterPos is null)
        {
            return [];
        }

        var steps = await chainOfCommandService
            .ResolveApprovalChainAsync(requesterPos, documentTypeCode, maxDepth, fallbackToOuManager, utc, cancellationToken)
            .ConfigureAwait(false);

        if (steps.Count == 0)
        {
            return [];
        }

        var posRefs = steps.Select(s => s.EffectiveApproverPosition.RefId).Distinct(StringComparer.Ordinal).ToArray();
        var incumbentsMap = await incumbentResolver
            .GetIncumbentsByPositionRefIdsAsync(posRefs, includeActing: true, asOfUtc: utc, cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        return steps
            .Select(step =>
            {
                var incumbents = incumbentsMap.TryGetValue(step.EffectiveApproverPosition.RefId, out var list) ? list : [];
                return new ResolvedHumanApprovalStepDto(
                    StepOrder: step.StepOrder,
                    Resolution: PeopleDirectoryMapper.ToHumanApproverDto(requesterPos, step, incumbents));
            })
            .ToList();
    }

    public async Task<ResolvedHumanApproverDto?> ResolveApproverByAmountLimitAsync(
        string requesterPersonRefId,
        decimal requiredAmount,
        string currency,
        string? legalEntityRefId,
        string? documentTypeCode,
        bool fallbackToOuManager,
        DateTimeOffset? asOfUtc,
        CancellationToken cancellationToken)
    {
        var utc = (asOfUtc ?? DateTimeOffset.UtcNow).ToUniversalTime();
        var requesterPos = await ResolveRequesterPrimaryPositionRefAsync(requesterPersonRefId, legalEntityRefId, utc, cancellationToken)
            .ConfigureAwait(false);

        if (requesterPos is null)
        {
            return null;
        }

        var seatResolution = await chainOfCommandService
            .ResolveManagerByApprovalLimitAsync(requesterPos, requiredAmount, currency, documentTypeCode, fallbackToOuManager, utc, cancellationToken)
            .ConfigureAwait(false);

        return seatResolution is null
            ? null
            : await HydrateHumanApproverAsync(requesterPos, seatResolution, utc, cancellationToken).ConfigureAwait(false);
    }

    public async Task<ResolvedHumanApproverDto?> ResolveApproverByMinJobGradeAsync(
        string requesterPersonRefId,
        int? minRankOrder,
        string? minJobLevelCategory,
        string? legalEntityRefId,
        string? documentTypeCode,
        bool fallbackToOuManager,
        DateTimeOffset? asOfUtc,
        CancellationToken cancellationToken)
    {
        var utc = (asOfUtc ?? DateTimeOffset.UtcNow).ToUniversalTime();
        var requesterPos = await ResolveRequesterPrimaryPositionRefAsync(requesterPersonRefId, legalEntityRefId, utc, cancellationToken)
            .ConfigureAwait(false);

        if (requesterPos is null)
        {
            return null;
        }

        var seatResolution = await chainOfCommandService
            .ResolveManagerByMinJobGradeAsync(requesterPos, minRankOrder, minJobLevelCategory, documentTypeCode, fallbackToOuManager, utc, cancellationToken)
            .ConfigureAwait(false);

        return seatResolution is null
            ? null
            : await HydrateHumanApproverAsync(requesterPos, seatResolution, utc, cancellationToken).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<WorkerDirectoryDto>> GetDirectReportWorkersAsync(
        string managerPersonRefId,
        string? legalEntityRefId,
        bool includeActing,
        DateTimeOffset? asOfUtc,
        CancellationToken cancellationToken)
    {
        var utc = (asOfUtc ?? DateTimeOffset.UtcNow).ToUniversalTime();
        var managerPos = await ResolveRequesterPrimaryPositionRefAsync(managerPersonRefId, legalEntityRefId, utc, cancellationToken)
            .ConfigureAwait(false);

        if (managerPos is null)
        {
            return [];
        }

        var directReportPositions = await chainOfCommandService
            .GetDirectReportsAsync(managerPos, includeInactive: false, asOfUtc: utc, cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        if (directReportPositions.Count == 0)
        {
            return [];
        }

        var posRefs = directReportPositions.Select(p => p.RefId).ToArray();
        var incumbentsMap = await incumbentResolver
            .GetIncumbentsByPositionRefIdsAsync(posRefs, includeActing, utc, cancellationToken)
            .ConfigureAwait(false);

        return incumbentsMap.Values
            .SelectMany(x => x)
            .Select(x => x.Worker)
            .DistinctBy(w => w.WorkRelationshipRefId, StringComparer.Ordinal)
            .ToList();
    }

    private async Task<string?> ResolveRequesterPrimaryPositionRefAsync(
        string requesterPersonRefId,
        string? legalEntityRefId,
        DateTimeOffset utc,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(requesterPersonRefId))
        {
            return null;
        }

        var relationships = await dbContext.WorkRelationships
            .ApplySpecification(new GetWorkRelationshipsForRequesterSpec(requesterPersonRefId, legalEntityRefId))
            .AsSplitQuery()
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        foreach (var wr in relationships)
        {
            var status = wr.GetStatusAsOf(utc);
            if (!WorkRelationshipStatus.FromKey(status).IsOperational)
            {
                continue;
            }

            var seat = wr.GetPrimaryPositionAsOf(utc);
            if (seat is not null)
            {
                return seat.PositionRefId;
            }
        }

        return null;
    }

    private async Task<ResolvedHumanApproverDto> HydrateHumanApproverAsync(
        string requesterPositionRefId,
        EffectiveManagerResolutionDto seatResolution,
        DateTimeOffset utc,
        CancellationToken cancellationToken)
    {
        var incumbents = await incumbentResolver
            .GetPositionIncumbentsAsync(seatResolution.EffectiveApproverPosition.RefId, includeActing: true, asOfUtc: utc, cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        return PeopleDirectoryMapper.ToHumanApproverDto(requesterPositionRefId, seatResolution, incumbents);
    }
}
