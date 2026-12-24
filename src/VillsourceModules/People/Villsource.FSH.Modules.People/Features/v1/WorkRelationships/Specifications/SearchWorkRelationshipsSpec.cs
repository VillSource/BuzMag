using System.Linq.Expressions;
using FSH.Framework.Persistence;
using Microsoft.EntityFrameworkCore;
using Villsource.FSH.Modules.People.Contracts.Constants;
using Villsource.FSH.Modules.People.Contracts.v1.WorkRelationships;
using Villsource.FSH.Modules.People.Domain.WorkRelationships;

namespace Villsource.FSH.Modules.People.Features.v1.WorkRelationships.Specifications;

internal sealed record WorkRelationshipSearchRow(
    Guid Id,
    DateTimeOffset OriginalHireDate,
    WorkRelationshipSummaryDto Dto);

internal sealed class SearchWorkRelationshipsSpec : Specification<WorkRelationship, WorkRelationshipSearchRow>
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

    public SearchWorkRelationshipsSpec(SearchWorkRelationshipsQuery request, DateTimeOffset evaluatedUtc, bool useILike = true)
    {
        ArgumentNullException.ThrowIfNull(request);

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
            var isActive = request.IsActive.Value;
            Where(w => w.IsActive == isActive);
        }

        if (!string.IsNullOrWhiteSpace(request.Status))
        {
            var statusKey = WorkRelationshipStatus.FromKey(request.Status).Key;
            if (request.AsOfUtc.HasValue)
            {
                Where(w => w.Periods.Any(p =>
                    p.Status == statusKey &&
                    (!p.EffectiveTo.HasValue || p.EffectiveTo.Value > p.EffectiveFrom) &&
                    p.EffectiveFrom <= evaluatedUtc &&
                    (!p.EffectiveTo.HasValue || p.EffectiveTo.Value > evaluatedUtc)));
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
                a.EffectiveFrom <= evaluatedUtc &&
                (!a.EffectiveTo.HasValue || a.EffectiveTo.Value > evaluatedUtc)));
        }

        if (!string.IsNullOrWhiteSpace(request.PositionRefId))
        {
            var posRef = request.PositionRefId.Trim();
            Where(w => w.PositionAssignments.Any(a =>
                a.PositionRefId == posRef &&
                (!a.EffectiveTo.HasValue || a.EffectiveTo.Value > a.EffectiveFrom) &&
                a.EffectiveFrom <= evaluatedUtc &&
                (!a.EffectiveTo.HasValue || a.EffectiveTo.Value > evaluatedUtc)));
        }

        if (!string.IsNullOrWhiteSpace(request.Keyword))
        {
            var kw = request.Keyword.Trim();
            if (useILike)
            {
                var pattern = $"%{kw}%";
                Where(w =>
                    EF.Functions.ILike(w.WorkerCode, pattern) ||
                    (w.Person != null && (
                        EF.Functions.ILike(w.Person.FirstName, pattern) ||
                        EF.Functions.ILike(w.Person.LastName, pattern) ||
                        EF.Functions.ILike(w.Person.InternationalFirstName, pattern) ||
                        EF.Functions.ILike(w.Person.InternationalLastName, pattern) ||
                        EF.Functions.ILike(w.Person.PrimaryWorkEmail, pattern))));
            }
            else
            {
                Where(w =>
                    w.WorkerCode.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                    (w.Person != null && (
                        w.Person.FirstName.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                        w.Person.LastName.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                        w.Person.InternationalFirstName.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                        w.Person.InternationalLastName.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                        w.Person.PrimaryWorkEmail.Contains(kw, StringComparison.OrdinalIgnoreCase))));
            }
        }

        ApplySortingOverride(
            sortExpression: request.Sort,
            applyDefaultOrdering: () => OrderBy(w => w.WorkerCode),
            sortMappings: SortMappings);

        Select(w => new WorkRelationshipSearchRow(
            w.Id,
            w.OriginalHireDate,
            new WorkRelationshipSummaryDto(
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
                w.CurrentStatus,
                w.CurrentStatus,
                w.IsPrimaryRelationship,
                w.IsActive,
                w.HireDate,
                w.ProbationEndDate,
                w.ExpectedEndDate,
                w.TerminationDate,
                null,
                null,
                null,
                null)));
    }
}
