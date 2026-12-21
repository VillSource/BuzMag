using Microsoft.EntityFrameworkCore;
using Villsource.FSH.Modules.Organization.Contracts.Services;
using Villsource.FSH.Modules.Organization.Contracts.Services.Dtos;
using Villsource.FSH.Modules.People.Contracts.Constants;
using Villsource.FSH.Modules.People.Contracts.Services;
using Villsource.FSH.Modules.People.Contracts.Services.Dtos;
using Villsource.FSH.Modules.People.Data;
using Villsource.FSH.Modules.People.Domain.Persons;
using Villsource.FSH.Modules.People.Domain.PositionAssignments;
using Villsource.FSH.Modules.People.Domain.WorkRelationships;

namespace Villsource.FSH.Modules.People.Services;

public sealed class PeopleDirectoryService(
    PeopleDbContext dbContext,
    IChainOfCommandService chainOfCommandService) : IPeopleDirectoryService
{
    public async Task<PersonDirectoryDto?> GetPersonByRefIdAsync(
        string personRefId,
        DateTimeOffset? asOfUtc = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(personRefId)) return null;
        var utc = (asOfUtc ?? DateTimeOffset.UtcNow).ToUniversalTime();
        var trimmed = personRefId.Trim();

        var person = await dbContext.Persons
            .AsNoTracking()
            .Include(p => p.NameHistory)
            .FirstOrDefaultAsync(p => p.ReferenceId == trimmed, cancellationToken)
            .ConfigureAwait(false);

        return person is null
            ? null
            : await BuildPersonDirectoryDtoAsync(person, utc, cancellationToken).ConfigureAwait(false);
    }

    public async Task<PersonDirectoryDto?> GetPersonByUserIdAsync(
        string userId,
        DateTimeOffset? asOfUtc = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userId)) return null;
        var utc = (asOfUtc ?? DateTimeOffset.UtcNow).ToUniversalTime();
        var trimmed = userId.Trim();

        var person = await dbContext.Persons
            .AsNoTracking()
            .Include(p => p.NameHistory)
            .FirstOrDefaultAsync(p => p.UserId == trimmed, cancellationToken)
            .ConfigureAwait(false);

        return person is null
            ? null
            : await BuildPersonDirectoryDtoAsync(person, utc, cancellationToken).ConfigureAwait(false);
    }

    public async Task<WorkerDirectoryDto?> GetWorkerByRefIdAsync(
        string workRelationshipRefId,
        DateTimeOffset? asOfUtc = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(workRelationshipRefId)) return null;
        var utc = (asOfUtc ?? DateTimeOffset.UtcNow).ToUniversalTime();
        var trimmed = workRelationshipRefId.Trim();

        var wr = await dbContext.WorkRelationships
            .AsNoTracking()
            .Include(x => x.Person!)
                .ThenInclude(p => p.NameHistory)
            .Include(x => x.Periods)
            .Include(x => x.PositionAssignments)
            .FirstOrDefaultAsync(x => x.ReferenceId == trimmed, cancellationToken)
            .ConfigureAwait(false);

        return wr?.Person is null ? null : MapWorkerDirectoryDto(wr, wr.Person, utc);
    }

    public async Task<WorkerDirectoryDto?> GetWorkerByCodeAsync(
        string legalEntityRefId,
        string workerCode,
        DateTimeOffset? asOfUtc = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(legalEntityRefId) || string.IsNullOrWhiteSpace(workerCode))
        {
            return null;
        }

        var utc = (asOfUtc ?? DateTimeOffset.UtcNow).ToUniversalTime();
        var leRef = legalEntityRefId.Trim();
        var code = workerCode.Trim().ToUpperInvariant();

        var wr = await dbContext.WorkRelationships
            .AsNoTracking()
            .Include(x => x.Person!)
                .ThenInclude(p => p.NameHistory)
            .Include(x => x.Periods)
            .Include(x => x.PositionAssignments)
            .FirstOrDefaultAsync(x => x.LegalEntityRefId == leRef && x.WorkerCode == code, cancellationToken)
            .ConfigureAwait(false);

        return wr?.Person is null ? null : MapWorkerDirectoryDto(wr, wr.Person, utc);
    }

    public async Task<IReadOnlyList<PositionIncumbentWorkerDto>> GetPositionIncumbentsAsync(
        string positionRefId,
        bool includeActing = false,
        DateTimeOffset? asOfUtc = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(positionRefId))
        {
            return [];
        }

        var map = await GetIncumbentsByPositionRefIdsAsync([positionRefId.Trim()], includeActing, asOfUtc, cancellationToken)
            .ConfigureAwait(false);

        return map.TryGetValue(positionRefId.Trim(), out var list) ? list : [];
    }

    public async Task<IReadOnlyDictionary<string, IReadOnlyList<PositionIncumbentWorkerDto>>> GetIncumbentsByPositionRefIdsAsync(
        IReadOnlyCollection<string> positionRefIds,
        bool includeActing = false,
        DateTimeOffset? asOfUtc = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(positionRefIds);

        var refs = positionRefIds
            .Where(r => !string.IsNullOrWhiteSpace(r))
            .Select(r => r.Trim())
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        var empty = new Dictionary<string, IReadOnlyList<PositionIncumbentWorkerDto>>(StringComparer.Ordinal);
        if (refs.Length == 0)
        {
            return empty;
        }

        var utc = (asOfUtc ?? DateTimeOffset.UtcNow).ToUniversalTime();
        var actingKey = PositionAssignmentType.Acting.Key;

        var assignmentsQuery = dbContext.PositionAssignments
            .AsNoTracking()
            .Where(a =>
                refs.Contains(a.PositionRefId) &&
                (!a.EffectiveTo.HasValue || a.EffectiveTo.Value > a.EffectiveFrom) &&
                a.EffectiveFrom <= utc &&
                (!a.EffectiveTo.HasValue || a.EffectiveTo.Value > utc));

        if (!includeActing)
        {
            assignmentsQuery = assignmentsQuery.Where(a => a.AssignmentType != actingKey);
        }

        var assignments = await assignmentsQuery.ToListAsync(cancellationToken).ConfigureAwait(false);
        if (assignments.Count == 0)
        {
            return refs.ToDictionary(r => r, _ => (IReadOnlyList<PositionIncumbentWorkerDto>)[], StringComparer.Ordinal);
        }

        var wrIds = assignments.Select(a => a.WorkRelationshipId).Distinct().ToArray();
        var relationships = await dbContext.WorkRelationships
            .AsNoTracking()
            .Include(w => w.Person!)
                .ThenInclude(p => p.NameHistory)
            .Include(w => w.Periods)
            .Include(w => w.PositionAssignments)
            .Where(w => wrIds.Contains(w.Id) && w.Person != null && w.Person.IsActive)
            .ToDictionaryAsync(w => w.Id, cancellationToken)
            .ConfigureAwait(false);

        var result = refs.ToDictionary(
            r => r,
            _ => new List<PositionIncumbentWorkerDto>(),
            StringComparer.Ordinal);

        foreach (var assignment in assignments.OrderByDescending(a => a.IsPrimary).ThenBy(a => a.EffectiveFrom))
        {
            if (!relationships.TryGetValue(assignment.WorkRelationshipId, out var wr) || wr.Person is null)
            {
                continue;
            }

            var statusAsOf = wr.GetStatusAsOf(utc);
            if (!WorkRelationshipStatus.FromKey(statusAsOf).IsOperational)
            {
                continue;
            }

            var workerDto = MapWorkerDirectoryDto(wr, wr.Person, utc);
            result[assignment.PositionRefId].Add(new PositionIncumbentWorkerDto(
                PositionAssignmentRefId: assignment.ReferenceId,
                PositionRefId: assignment.PositionRefId,
                AssignmentType: assignment.AssignmentType,
                IsPrimary: assignment.IsPrimary,
                ConsumesHeadcount: assignment.ConsumesHeadcount,
                FtePercentage: assignment.FtePercentage,
                EffectiveFrom: assignment.EffectiveFrom,
                EffectiveTo: assignment.EffectiveTo,
                Worker: workerDto));
        }

        return result.ToDictionary(
            kvp => kvp.Key,
            kvp => (IReadOnlyList<PositionIncumbentWorkerDto>)kvp.Value,
            StringComparer.Ordinal);
    }

    public async Task<ResolvedHumanApproverDto?> ResolveEffectiveManagerAsync(
        string requesterPersonRefId,
        string? legalEntityRefId = null,
        string? documentTypeCode = null,
        bool fallbackToOuManager = true,
        bool climbToFirstActive = true,
        DateTimeOffset? asOfUtc = null,
        CancellationToken cancellationToken = default)
    {
        var utc = (asOfUtc ?? DateTimeOffset.UtcNow).ToUniversalTime();
        var requesterPos = await ResolveRequesterPrimaryPositionRefAsync(requesterPersonRefId, legalEntityRefId, utc, cancellationToken)
            .ConfigureAwait(false);

        if (requesterPos is null)
        {
            return null;
        }

        var seatResolution = await chainOfCommandService
            .ResolveEffectiveManagerAsync(
                positionRefId: requesterPos,
                documentTypeCode: documentTypeCode,
                fallbackToOuManager: fallbackToOuManager,
                climbToFirstActive: climbToFirstActive,
                asOfUtc: utc,
                cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        return seatResolution is null
            ? null
            : await HydrateHumanApproverAsync(requesterPos, seatResolution, utc, cancellationToken).ConfigureAwait(false);
    }

    public async Task<ResolvedHumanApproverDto?> ResolveEffectiveManagerByUserIdAsync(
        string requesterUserId,
        string? legalEntityRefId = null,
        string? documentTypeCode = null,
        bool fallbackToOuManager = true,
        bool climbToFirstActive = true,
        DateTimeOffset? asOfUtc = null,
        CancellationToken cancellationToken = default)
    {
        var person = await GetPersonByUserIdAsync(requesterUserId, asOfUtc, cancellationToken).ConfigureAwait(false);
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
        string? legalEntityRefId = null,
        string? documentTypeCode = null,
        int maxDepth = 15,
        bool fallbackToOuManager = true,
        DateTimeOffset? asOfUtc = null,
        CancellationToken cancellationToken = default)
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
        var incumbentsMap = await GetIncumbentsByPositionRefIdsAsync(posRefs, includeActing: true, asOfUtc: utc, cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        var output = new List<ResolvedHumanApprovalStepDto>(steps.Count);
        foreach (var step in steps)
        {
            var incumbents = incumbentsMap.TryGetValue(step.EffectiveApproverPosition.RefId, out var list)
                ? list
                : [];
            output.Add(new ResolvedHumanApprovalStepDto(
                StepOrder: step.StepOrder,
                Resolution: MapHumanApprover(requesterPos, step, incumbents)));
        }

        return output;
    }

    public async Task<ResolvedHumanApproverDto?> ResolveApproverByAmountLimitAsync(
        string requesterPersonRefId,
        decimal requiredAmount,
        string currency,
        string? legalEntityRefId = null,
        string? documentTypeCode = null,
        bool fallbackToOuManager = true,
        DateTimeOffset? asOfUtc = null,
        CancellationToken cancellationToken = default)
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
        int? minRankOrder = null,
        string? minJobLevelCategory = null,
        string? legalEntityRefId = null,
        string? documentTypeCode = null,
        bool fallbackToOuManager = true,
        DateTimeOffset? asOfUtc = null,
        CancellationToken cancellationToken = default)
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
        string? legalEntityRefId = null,
        bool includeActing = false,
        DateTimeOffset? asOfUtc = null,
        CancellationToken cancellationToken = default)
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
        var incumbentsMap = await GetIncumbentsByPositionRefIdsAsync(posRefs, includeActing, utc, cancellationToken)
            .ConfigureAwait(false);

        return incumbentsMap.Values
            .SelectMany(x => x)
            .Select(x => x.Worker)
            .DistinctBy(w => w.WorkRelationshipRefId, StringComparer.Ordinal)
            .ToList();
    }

    // ── Private Helpers ───────────────────────────────────────────────────────

    private async Task<PersonDirectoryDto> BuildPersonDirectoryDtoAsync(
        Person person,
        DateTimeOffset utc,
        CancellationToken cancellationToken)
    {
        var relationships = await dbContext.WorkRelationships
            .AsNoTracking()
            .Include(w => w.Periods)
            .Include(w => w.PositionAssignments)
            .Where(w => w.PersonId == person.Id)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var activeRelSummaries = new List<WorkerRelationshipSummaryDto>();
        foreach (var wr in relationships.OrderByDescending(w => w.IsPrimaryRelationship).ThenBy(w => w.HireDate))
        {
            var statusAsOf = wr.GetStatusAsOf(utc);
            if (!WorkRelationshipStatus.FromKey(statusAsOf).IsOperational)
            {
                continue;
            }

            var primarySeat = wr.GetPrimaryPositionAsOf(utc);
            activeRelSummaries.Add(new WorkerRelationshipSummaryDto(
                WorkRelationshipRefId: wr.ReferenceId,
                LegalEntityRefId: wr.LegalEntityRefId,
                WorkerCode: wr.WorkerCode,
                WorkerType: wr.WorkerType,
                EngagementCategory: wr.EngagementCategory,
                Status: statusAsOf,
                IsPrimaryRelationship: wr.IsPrimaryRelationship,
                HireDate: wr.HireDate,
                PrimarySeat: primarySeat is null ? null : MapSeatSummary(primarySeat)));
        }

        var primarySeatOverall = activeRelSummaries
            .FirstOrDefault(r => r.IsPrimaryRelationship && r.PrimarySeat is not null)?.PrimarySeat
            ?? activeRelSummaries.FirstOrDefault(r => r.PrimarySeat is not null)?.PrimarySeat;

        var nameSlice = person.GetNameSliceAsOf(utc);
        var title = nameSlice?.Title ?? person.Title;
        var first = nameSlice?.FirstName ?? person.FirstName;
        var middle = nameSlice is not null ? nameSlice.MiddleName : person.MiddleName;
        var last = nameSlice?.LastName ?? person.LastName;
        var intlTitle = nameSlice?.InternationalTitle ?? person.InternationalTitle;
        var intlFirst = nameSlice?.InternationalFirstName ?? person.InternationalFirstName;
        var intlMiddle = nameSlice is not null ? nameSlice.InternationalMiddleName : person.InternationalMiddleName;
        var intlLast = nameSlice?.InternationalLastName ?? person.InternationalLastName;

        return new PersonDirectoryDto(
            PersonRefId: person.ReferenceId,
            UserId: person.UserId,
            Title: title,
            FirstName: first,
            MiddleName: middle,
            LastName: last,
            FullName: PersonRules.FormatFullName(title, first, middle, last),
            InternationalTitle: intlTitle,
            InternationalFirstName: intlFirst,
            InternationalMiddleName: intlMiddle,
            InternationalLastName: intlLast,
            InternationalFullName: PersonRules.FormatFullName(intlTitle, intlFirst, intlMiddle, intlLast),
            Nickname: person.Nickname,
            PrimaryWorkEmail: person.PrimaryWorkEmail,
            WorkPhone: person.WorkPhone,
            MobilePhone: person.MobilePhone,
            AvatarFileRefId: person.AvatarFileRefId,
            IsActive: person.IsActive,
            PrimarySeat: primarySeatOverall,
            ActiveWorkRelationships: activeRelSummaries);
    }

    private static WorkerDirectoryDto MapWorkerDirectoryDto(
        WorkRelationship wr,
        Person person,
        DateTimeOffset utc)
    {
        var nameSlice = person.GetNameSliceAsOf(utc);
        var fullName = nameSlice?.FullName ?? person.FullName;
        var intlName = nameSlice?.InternationalFullName ?? person.InternationalFullName;
        var statusAsOf = wr.GetStatusAsOf(utc);
        var primarySeat = wr.GetPrimaryPositionAsOf(utc);

        return new WorkerDirectoryDto(
            WorkRelationshipRefId: wr.ReferenceId,
            PersonRefId: person.ReferenceId,
            UserId: person.UserId,
            LegalEntityRefId: wr.LegalEntityRefId,
            WorkerCode: wr.WorkerCode,
            WorkerType: wr.WorkerType,
            EngagementCategory: wr.EngagementCategory,
            Status: statusAsOf,
            FullName: fullName,
            InternationalFullName: intlName,
            PrimaryWorkEmail: person.PrimaryWorkEmail,
            WorkPhone: person.WorkPhone,
            IsActive: person.IsActive && WorkRelationshipStatus.FromKey(statusAsOf).IsOperational,
            PrimarySeat: primarySeat is null ? null : MapSeatSummary(primarySeat));
    }

    private static WorkerSeatSummaryDto MapSeatSummary(PositionAssignment seat) =>
        new(
            PositionAssignmentRefId: seat.ReferenceId,
            LegalEntityRefId: seat.LegalEntityRefId,
            OrgUnitRefId: seat.OrgUnitRefId,
            PositionRefId: seat.PositionRefId,
            PositionCode: seat.PositionCode,
            PositionTitle: seat.PositionTitle,
            DefaultCostCenterRefId: seat.DefaultCostCenterRefId,
            WorkLocationTaxBranchRefId: seat.WorkLocationTaxBranchRefId,
            AssignmentType: seat.AssignmentType,
            IsPrimary: seat.IsPrimary,
            FtePercentage: seat.FtePercentage,
            EffectiveFrom: seat.EffectiveFrom,
            EffectiveTo: seat.EffectiveTo);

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

        var trimmedPersonRef = requesterPersonRefId.Trim();
        var query = dbContext.WorkRelationships
            .AsNoTracking()
            .Include(w => w.Periods)
            .Include(w => w.PositionAssignments)
            .Where(w => w.Person != null && w.Person.ReferenceId == trimmedPersonRef && w.Person.IsActive);

        if (!string.IsNullOrWhiteSpace(legalEntityRefId))
        {
            var leRef = legalEntityRefId.Trim();
            query = query.Where(w => w.LegalEntityRefId == leRef);
        }

        var relationships = await query.ToListAsync(cancellationToken).ConfigureAwait(false);
        foreach (var wr in relationships.OrderByDescending(w => w.IsPrimaryRelationship).ThenBy(w => w.HireDate))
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
        var incumbents = await GetPositionIncumbentsAsync(
                seatResolution.EffectiveApproverPosition.RefId,
                includeActing: true,
                asOfUtc: utc,
                cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        return MapHumanApprover(requesterPositionRefId, seatResolution, incumbents);
    }

    private static ResolvedHumanApproverDto MapHumanApprover(
        string requesterPositionRefId,
        EffectiveManagerResolutionDto seatResolution,
        IReadOnlyList<PositionIncumbentWorkerDto> incumbents)
    {
        var workers = incumbents.Select(i => i.Worker).ToList();
        var primary = incumbents
            .OrderByDescending(i => i.IsPrimary)
            .ThenBy(i => i.EffectiveFrom)
            .Select(i => i.Worker)
            .FirstOrDefault();

        return new ResolvedHumanApproverDto(
            RequesterPositionRefId: requesterPositionRefId,
            NominalManagerPosition: seatResolution.NominalManagerPosition,
            EffectiveApproverPosition: seatResolution.EffectiveApproverPosition,
            ResolutionSource: seatResolution.ResolutionSource,
            IsDelegated: seatResolution.IsDelegated,
            AppliedDelegation: seatResolution.ActiveDelegation,
            EffectiveApproverWorkers: workers,
            PrimaryApproverWorker: primary);
    }
}
