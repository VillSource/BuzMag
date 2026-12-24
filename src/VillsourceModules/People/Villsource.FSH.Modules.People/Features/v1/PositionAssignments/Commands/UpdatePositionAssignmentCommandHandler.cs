using FSH.Framework.Core.Exceptions;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.FSH.Modules.People.Contracts.Constants;
using Villsource.FSH.Modules.People.Contracts.v1.PositionAssignments;
using Villsource.FSH.Modules.People.Data;
using Villsource.FSH.Modules.People.Domain.PositionAssignments;
using Villsource.FSH.Modules.People.Features.v1.PositionAssignments.Mappers;
using Villsource.FSH.Modules.People.Services;

namespace Villsource.FSH.Modules.People.Features.v1.PositionAssignments.Commands;

public sealed class UpdatePositionAssignmentCommandHandler(
    PeopleDbContext dbContext,
    IWorkRelationshipAggregateLoader aggregateLoader,
    IOrganizationReferenceValidator orgValidator,
    IWorkforceTransactionRecorder transactionRecorder)
    : IRequestHandler<UpdatePositionAssignmentCommand, string>
{
    public async ValueTask<string> Handle(UpdatePositionAssignmentCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var assignment = await dbContext.PositionAssignments
            .FirstOrDefaultAsync(a => a.ReferenceId == request.AssignmentRefId.Trim(), cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Position assignment '{request.AssignmentRefId}' was not found.");

        var wr = await aggregateLoader
            .RequireByIdAsync(assignment.WorkRelationshipId, WorkRelationshipLoadInclude.PositionAssignments, cancellationToken)
            .ConfigureAwait(false);

        if (!string.IsNullOrWhiteSpace(request.WorkLocationTaxBranchRefId))
        {
            var le = await orgValidator.RequireLegalEntityAsync(wr.LegalEntityRefId, cancellationToken).ConfigureAwait(false);
            await orgValidator.ValidateOptionalTaxBranchInLegalEntityAsync(le, request.WorkLocationTaxBranchRefId).ConfigureAwait(false);
        }

        var targetInAggregate = wr.PositionAssignments.First(a => a.Id == assignment.Id);
        if (targetInAggregate.IsPrimary)
        {
            var (utcFrom, utcTo) = PositionAssignmentRules.NormalizeAndValidateWindow(request.EffectiveFromUtc, request.EffectiveToUtc);
            if (wr.PositionAssignments.Any(a => a.Id != targetInAggregate.Id && a.IsPrimary && a.OverlapsWith(utcFrom, utcTo)))
            {
                throw new InvalidOperationException("Updated dates overlap with another primary position assignment on this work relationship.");
            }
        }

        var before = targetInAggregate.ToSnapshot();
        if (targetInAggregate.UpdateTerms(
                request.EffectiveFromUtc,
                request.EffectiveToUtc,
                request.FtePercentage,
                request.WorkLocationTaxBranchRefId,
                request.Reason))
        {
            var tx = transactionRecorder.CreateEntry(
                personId: wr.PersonId,
                personRefId: wr.Person!.ReferenceId,
                actionType: WorkforceActionType.PositionAssignmentUpdated,
                summary: $"Updated terms on position assignment '{targetInAggregate.PositionCode}'",
                effectiveDateUtc: targetInAggregate.EffectiveFrom,
                workRelationshipId: wr.Id,
                workRelationshipRefId: wr.ReferenceId,
                legalEntityRefId: wr.LegalEntityRefId,
                reasonCode: request.Reason,
                sourceChannel: request.SourceChannel,
                sourceDocumentRef: request.SourceDocumentRef,
                beforeSnapshot: before,
                afterSnapshot: targetInAggregate.ToSnapshot());

            targetInAggregate.AttachTransaction(tx.Id);
            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }

        return targetInAggregate.ReferenceId;
    }
}
