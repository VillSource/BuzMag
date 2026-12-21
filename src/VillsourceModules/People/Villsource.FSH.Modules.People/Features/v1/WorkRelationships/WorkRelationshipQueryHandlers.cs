using System.Linq.Expressions;
using FluentValidation;
using FSH.Framework.Core.Exceptions;
using FSH.Framework.Persistence;
using FSH.Framework.Shared.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.FSH.Modules.People.Contracts.Constants;
using Villsource.FSH.Modules.People.Contracts.v1.WorkRelationships;
using Villsource.FSH.Modules.People.Data;
using Villsource.FSH.Modules.People.Domain.WorkRelationships;

namespace Villsource.FSH.Modules.People.Features.v1.WorkRelationships;

public sealed class SearchWorkRelationshipsQueryValidator : AbstractValidator<SearchWorkRelationshipsQuery>
{
    public SearchWorkRelationshipsQueryValidator()
    {
        RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1).When(x => x.PageNumber.HasValue);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 200).When(x => x.PageSize.HasValue);
        RuleFor(x => x.WorkerType)
            .Must(WorkerType.IsValidKey)
            .When(x => !string.IsNullOrWhiteSpace(x.WorkerType));
        RuleFor(x => x.EngagementCategory)
            .Must(EngagementCategory.IsValidKey)
            .When(x => !string.IsNullOrWhiteSpace(x.EngagementCategory));
        RuleFor(x => x.Status)
            .Must(WorkRelationshipStatus.IsValidKey)
            .When(x => !string.IsNullOrWhiteSpace(x.Status));
    }
}

public sealed class SearchWorkRelationshipsSpec : Specification<WorkRelationship, WorkRelationshipSummaryDto>
{
    private static readonly IReadOnlyDictionary<string, Expression<Func<WorkRelationship, object>>> SortMappings =
        new Dictionary<string, Expression<Func<WorkRelationship, object>>>(StringComparer.OrdinalIgnoreCase)
        {
            ["workerCode"] = w => w.WorkerCode,
            ["workerType"] = w => w.WorkerType,
            ["status"] = w => w.CurrentStatus,
            ["hireDate"] = w => w.HireDate,
            ["createdOnUtc"] = w => w.CreatedOnUtc
        };

    public SearchWorkRelationshipsSpec(SearchWorkRelationshipsQuery request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var utc = (request.AsOfUtc ?? DateTimeOffset.UtcNow).ToUniversalTime();

        if (!string.IsNullOrWhiteSpace(request.LegalEntityRefId))
        {
            var leRef = request.LegalEntityRefId.Trim();
            Where(w => w.LegalEntityRefId == leRef);
        }

        if (!string.IsNullOrWhiteSpace(request.WorkerType))
        {
            var wt = WorkerType.FromKey(request.WorkerType).Key;
            Where(w => w.WorkerType == wt);
        }

        if (!string.IsNullOrWhiteSpace(request.EngagementCategory))
        {
            var ec = EngagementCategory.FromKey(request.EngagementCategory).Key;
            Where(w => w.EngagementCategory == ec);
        }

        if (request.IsActive.HasValue)
        {
            Where(w => w.IsActive == request.IsActive.Value);
        }

        if (!string.IsNullOrWhiteSpace(request.Status))
        {
            var statusKey = WorkRelationshipStatus.FromKey(request.Status).Key;
            if (request.AsOfUtc.HasValue)
            {
                Where(w => w.Periods.Any(p =>
                    p.Status == statusKey &&
                    (!p.EffectiveTo.HasValue || p.EffectiveTo.Value > p.EffectiveFrom) &&
                    p.EffectiveFrom <= utc &&
                    (!p.EffectiveTo.HasValue || p.EffectiveTo.Value > utc)));
            }
            else
            {
                Where(w => w.CurrentStatus == statusKey);
            }
        }

        if (!string.IsNullOrWhiteSpace(request.OrgUnitRefId))
        {
            var ouRef = request.OrgUnitRefId.Trim();
            Where(w => w.PositionAssignments.Any(a =>
                a.OrgUnitRefId == ouRef &&
                (!a.EffectiveTo.HasValue || a.EffectiveTo.Value > a.EffectiveFrom) &&
                a.EffectiveFrom <= utc &&
                (!a.EffectiveTo.HasValue || a.EffectiveTo.Value > utc)));
        }

        if (!string.IsNullOrWhiteSpace(request.PositionRefId))
        {
            var posRef = request.PositionRefId.Trim();
            Where(w => w.PositionAssignments.Any(a =>
                a.PositionRefId == posRef &&
                (!a.EffectiveTo.HasValue || a.EffectiveTo.Value > a.EffectiveFrom) &&
                a.EffectiveFrom <= utc &&
                (!a.EffectiveTo.HasValue || a.EffectiveTo.Value > utc)));
        }

        if (!string.IsNullOrWhiteSpace(request.Keyword))
        {
            var kw = request.Keyword.Trim();
            Where(w =>
                EF.Functions.ILike(w.WorkerCode, $"%{kw}%") ||
                (w.Person != null && (
                    EF.Functions.ILike(w.Person.FirstName, $"%{kw}%") ||
                    EF.Functions.ILike(w.Person.LastName, $"%{kw}%") ||
                    EF.Functions.ILike(w.Person.InternationalFirstName, $"%{kw}%") ||
                    EF.Functions.ILike(w.Person.InternationalLastName, $"%{kw}%") ||
                    EF.Functions.ILike(w.Person.PrimaryWorkEmail, $"%{kw}%"))));
        }

        ApplySortingOverride(
            sortExpression: request.Sort,
            applyDefaultOrdering: () => OrderBy(w => w.WorkerCode),
            sortMappings: SortMappings);

        Select(w => new WorkRelationshipSummaryDto(
            w.ReferenceId,
            w.Person != null ? w.Person.ReferenceId : string.Empty,
            w.Person != null ? w.Person.UserId : null,
            w.Person != null
                ? w.Person.Title + " " + w.Person.FirstName + " " + w.Person.LastName
                : string.Empty,
            w.Person != null
                ? w.Person.InternationalTitle + " " + w.Person.InternationalFirstName + " " + w.Person.InternationalLastName
                : string.Empty,
            w.Person != null ? w.Person.PrimaryWorkEmail : string.Empty,
            w.LegalEntityRefId,
            w.WorkerCode,
            w.WorkerType,
            w.EngagementCategory,
            w.Periods
                .Where(p =>
                    (!p.EffectiveTo.HasValue || p.EffectiveTo.Value > p.EffectiveFrom) &&
                    p.EffectiveFrom <= utc &&
                    (!p.EffectiveTo.HasValue || p.EffectiveTo.Value > utc))
                .OrderByDescending(p => p.EffectiveFrom)
                .Select(p => p.Status)
                .FirstOrDefault() ?? w.CurrentStatus,
            w.CurrentStatus,
            w.IsPrimaryRelationship,
            w.IsActive,
            w.HireDate,
            w.ProbationEndDate,
            w.ExpectedEndDate,
            w.TerminationDate,
            w.PositionAssignments
                .Where(a => a.IsPrimary && (!a.EffectiveTo.HasValue || a.EffectiveTo.Value > a.EffectiveFrom) && a.EffectiveFrom <= utc && (!a.EffectiveTo.HasValue || a.EffectiveTo.Value > utc))
                .OrderByDescending(a => a.EffectiveFrom)
                .Select(a => a.PositionRefId)
                .FirstOrDefault(),
            w.PositionAssignments
                .Where(a => a.IsPrimary && (!a.EffectiveTo.HasValue || a.EffectiveTo.Value > a.EffectiveFrom) && a.EffectiveFrom <= utc && (!a.EffectiveTo.HasValue || a.EffectiveTo.Value > utc))
                .OrderByDescending(a => a.EffectiveFrom)
                .Select(a => a.PositionCode)
                .FirstOrDefault(),
            w.PositionAssignments
                .Where(a => a.IsPrimary && (!a.EffectiveTo.HasValue || a.EffectiveTo.Value > a.EffectiveFrom) && a.EffectiveFrom <= utc && (!a.EffectiveTo.HasValue || a.EffectiveTo.Value > utc))
                .OrderByDescending(a => a.EffectiveFrom)
                .Select(a => a.PositionTitle)
                .FirstOrDefault(),
            w.PositionAssignments
                .Where(a => a.IsPrimary && (!a.EffectiveTo.HasValue || a.EffectiveTo.Value > a.EffectiveFrom) && a.EffectiveFrom <= utc && (!a.EffectiveTo.HasValue || a.EffectiveTo.Value > utc))
                .OrderByDescending(a => a.EffectiveFrom)
                .Select(a => a.OrgUnitRefId)
                .FirstOrDefault()));
    }
}

public sealed class SearchWorkRelationshipsQueryHandler(PeopleDbContext dbContext)
    : IRequestHandler<SearchWorkRelationshipsQuery, PagedResponse<WorkRelationshipSummaryDto>>
{
    public async ValueTask<PagedResponse<WorkRelationshipSummaryDto>> Handle(
        SearchWorkRelationshipsQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        return await dbContext.WorkRelationships
            .ApplySpecification(new SearchWorkRelationshipsSpec(request))
            .ToPagedResponseAsync(request, cancellationToken)
            .ConfigureAwait(false);
    }
}

public sealed class GetWorkRelationshipByRefIdQueryHandler(PeopleDbContext dbContext)
    : IRequestHandler<GetWorkRelationshipByRefIdQuery, WorkRelationshipDetailDto>
{
    public async ValueTask<WorkRelationshipDetailDto> Handle(
        GetWorkRelationshipByRefIdQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var utc = (request.AsOfUtc ?? DateTimeOffset.UtcNow).ToUniversalTime();

        var wr = await dbContext.WorkRelationships
            .AsNoTracking()
            .Include(w => w.Person!)
                .ThenInclude(p => p.NameHistory)
            .Include(w => w.Periods)
            .FirstOrDefaultAsync(w => w.ReferenceId == request.WorkRelationshipRefId.Trim(), cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Work relationship '{request.WorkRelationshipRefId}' was not found.");

        var person = wr.Person ?? throw new NotFoundException($"Person for work relationship '{wr.ReferenceId}' was not found.");
        var nameSlice = person.GetNameSliceAsOf(utc);

        var periods = wr.Periods
            .Where(p => !p.IsDeleted && (!p.EffectiveTo.HasValue || p.EffectiveTo.Value > p.EffectiveFrom))
            .OrderByDescending(p => p.EffectiveFrom)
            .Select(p => new WorkRelationshipPeriodDto(
                p.ReferenceId,
                p.Status,
                p.EngagementCategory,
                p.EffectiveFrom,
                p.EffectiveTo,
                p.ReasonCode,
                p.SourceTransactionId))
            .ToList();

        return new WorkRelationshipDetailDto(
            ReferenceId: wr.ReferenceId,
            PersonRefId: person.ReferenceId,
            UserId: person.UserId,
            FullName: nameSlice?.FullName ?? person.FullName,
            InternationalFullName: nameSlice?.InternationalFullName ?? person.InternationalFullName,
            PrimaryWorkEmail: person.PrimaryWorkEmail,
            LegalEntityRefId: wr.LegalEntityRefId,
            WorkerCode: wr.WorkerCode,
            WorkerType: wr.WorkerType,
            EngagementCategory: wr.EngagementCategory,
            AgencyVendorRefId: wr.AgencyVendorRefId,
            StatusAsOf: wr.GetStatusAsOf(utc),
            CurrentStatus: wr.CurrentStatus,
            IsPrimaryRelationship: wr.IsPrimaryRelationship,
            IsActive: wr.IsActive,
            OriginalHireDate: wr.OriginalHireDate,
            HireDate: wr.HireDate,
            ProbationEndDate: wr.ProbationEndDate,
            ExpectedEndDate: wr.ExpectedEndDate,
            TerminationDate: wr.TerminationDate,
            TerminationCategory: wr.TerminationCategory,
            TerminationReason: wr.TerminationReason,
            NoticePeriodDays: wr.NoticePeriodDays,
            IsEligibleForRehire: wr.IsEligibleForRehire,
            EvaluatedAsOfUtc: utc,
            StatusPeriods: periods,
            CreatedOnUtc: wr.CreatedOnUtc,
            LastModifiedOnUtc: wr.LastModifiedOnUtc);
    }
}

public sealed class GetWorkRelationshipsByPersonQueryHandler(PeopleDbContext dbContext)
    : IRequestHandler<GetWorkRelationshipsByPersonQuery, IReadOnlyList<WorkRelationshipSummaryDto>>
{
    public async ValueTask<IReadOnlyList<WorkRelationshipSummaryDto>> Handle(
        GetWorkRelationshipsByPersonQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var utc = (request.AsOfUtc ?? DateTimeOffset.UtcNow).ToUniversalTime();

        var person = await dbContext.Persons
            .AsNoTracking()
            .Include(p => p.NameHistory)
            .FirstOrDefaultAsync(p => p.ReferenceId == request.PersonRefId.Trim(), cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Person '{request.PersonRefId}' was not found.");

        var relationships = await dbContext.WorkRelationships
            .AsNoTracking()
            .Include(w => w.Periods)
            .Include(w => w.PositionAssignments)
            .Where(w => w.PersonId == person.Id)
            .OrderByDescending(w => w.IsPrimaryRelationship)
            .ThenByDescending(w => w.HireDate)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var nameSlice = person.GetNameSliceAsOf(utc);
        var fullName = nameSlice?.FullName ?? person.FullName;
        var intlName = nameSlice?.InternationalFullName ?? person.InternationalFullName;

        return relationships.Select(w =>
        {
            var primarySeat = w.GetPrimaryPositionAsOf(utc);
            return new WorkRelationshipSummaryDto(
                ReferenceId: w.ReferenceId,
                PersonRefId: person.ReferenceId,
                UserId: person.UserId,
                FullName: fullName,
                InternationalFullName: intlName,
                PrimaryWorkEmail: person.PrimaryWorkEmail,
                LegalEntityRefId: w.LegalEntityRefId,
                WorkerCode: w.WorkerCode,
                WorkerType: w.WorkerType,
                EngagementCategory: w.EngagementCategory,
                StatusAsOf: w.GetStatusAsOf(utc),
                CurrentStatus: w.CurrentStatus,
                IsPrimaryRelationship: w.IsPrimaryRelationship,
                IsActive: w.IsActive,
                HireDate: w.HireDate,
                ProbationEndDate: w.ProbationEndDate,
                ExpectedEndDate: w.ExpectedEndDate,
                TerminationDate: w.TerminationDate,
                PrimaryPositionRefId: primarySeat?.PositionRefId,
                PrimaryPositionCode: primarySeat?.PositionCode,
                PrimaryPositionTitle: primarySeat?.PositionTitle,
                PrimaryOrgUnitRefId: primarySeat?.OrgUnitRefId);
        }).ToList();
    }
}
