using System.Linq.Expressions;
using FSH.Framework.Persistence;
using Microsoft.EntityFrameworkCore;
using Villsource.FSH.Modules.People.Contracts.Constants;
using Villsource.FSH.Modules.People.Contracts.v1.Transactions;
using Villsource.FSH.Modules.People.Domain.Transactions;

namespace Villsource.FSH.Modules.People.Features.v1.Transactions.Specifications;

internal sealed class SearchWorkforceTransactionsSpec : Specification<WorkforceTransaction, WorkforceTransactionSummaryDto>
{
    private static readonly IReadOnlyDictionary<string, Expression<Func<WorkforceTransaction, object>>> SortMappings =
        new Dictionary<string, Expression<Func<WorkforceTransaction, object>>>(StringComparer.OrdinalIgnoreCase)
        {
            ["effectiveDateUtc"] = t => t.EffectiveDateUtc,
            ["recordedOnUtc"] = t => t.RecordedOnUtc,
            ["actionType"] = t => t.ActionType,
            ["lifecycleState"] = t => t.LifecycleState
        };

    public SearchWorkforceTransactionsSpec(SearchWorkforceTransactionsQuery request, bool useILike = true)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!string.IsNullOrWhiteSpace(request.PersonRefId))
        {
            var pRef = request.PersonRefId.Trim();
            Where(t => t.PersonRefId == pRef);
        }

        if (!string.IsNullOrWhiteSpace(request.WorkRelationshipRefId))
        {
            var wRef = request.WorkRelationshipRefId.Trim();
            Where(t => t.WorkRelationshipRefId == wRef);
        }

        if (!string.IsNullOrWhiteSpace(request.LegalEntityRefId))
        {
            var leRef = request.LegalEntityRefId.Trim();
            Where(t => t.LegalEntityRefId == leRef);
        }

        if (!string.IsNullOrWhiteSpace(request.ActionType))
        {
            var at = WorkforceActionType.FromKey(request.ActionType).Key;
            Where(t => t.ActionType == at);
        }

        if (!string.IsNullOrWhiteSpace(request.LifecycleState))
        {
            var ls = TransactionLifecycleState.FromKey(request.LifecycleState).Key;
            Where(t => t.LifecycleState == ls);
        }

        if (request.EffectiveFromUtc.HasValue)
        {
            var from = request.EffectiveFromUtc.Value.ToUniversalTime();
            Where(t => t.EffectiveDateUtc >= from);
        }

        if (request.EffectiveToUtc.HasValue)
        {
            var to = request.EffectiveToUtc.Value.ToUniversalTime();
            Where(t => t.EffectiveDateUtc <= to);
        }

        if (!string.IsNullOrWhiteSpace(request.Keyword))
        {
            var kw = request.Keyword.Trim();
            if (useILike)
            {
                var pattern = $"%{kw}%";
                Where(t =>
                    EF.Functions.ILike(t.Summary, pattern) ||
                    (t.ReasonCode != null && EF.Functions.ILike(t.ReasonCode, pattern)) ||
                    (t.SourceDocumentRef != null && EF.Functions.ILike(t.SourceDocumentRef, pattern)));
            }
            else
            {
                Where(t =>
                    t.Summary.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                    (t.ReasonCode != null && t.ReasonCode.Contains(kw, StringComparison.OrdinalIgnoreCase)) ||
                    (t.SourceDocumentRef != null && t.SourceDocumentRef.Contains(kw, StringComparison.OrdinalIgnoreCase)));
            }
        }

        ApplySortingOverride(
            sortExpression: request.Sort,
            applyDefaultOrdering: () => OrderByDescending(t => t.RecordedOnUtc),
            sortMappings: SortMappings);

        Select(t => new WorkforceTransactionSummaryDto(
            t.ReferenceId,
            t.PersonRefId,
            t.WorkRelationshipRefId,
            t.LegalEntityRefId,
            t.ActionType,
            t.LifecycleState,
            t.ReasonCode,
            t.Summary,
            t.EffectiveDateUtc,
            t.RecordedOnUtc,
            t.SourceChannel,
            t.SourceDocumentRef,
            t.InitiatedByUserId,
            t.ApprovedByUserId,
            t.CorrectionOfTransactionRefId));
    }
}
