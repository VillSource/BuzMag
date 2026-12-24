using FSH.Framework.Persistence;
using Villsource.FSH.Modules.People.Contracts.v1.Transactions;
using Villsource.FSH.Modules.People.Domain.Transactions;

namespace Villsource.FSH.Modules.People.Features.v1.Transactions.Specifications;

internal sealed class GetPersonTimelineSpec : Specification<WorkforceTransaction, WorkforceTransactionSummaryDto>
{
    public GetPersonTimelineSpec(Guid personId, string? workRelationshipRefId = null)
    {
        Where(t => t.PersonId == personId);

        if (!string.IsNullOrWhiteSpace(workRelationshipRefId))
        {
            var wrRef = workRelationshipRefId.Trim();
            Where(t => t.WorkRelationshipRefId == wrRef);
        }

        OrderByDescending(t => t.EffectiveDateUtc);
        ThenByDescending(t => t.RecordedOnUtc);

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
