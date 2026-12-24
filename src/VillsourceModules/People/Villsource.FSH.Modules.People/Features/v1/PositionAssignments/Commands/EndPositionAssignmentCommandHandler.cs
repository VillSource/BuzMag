using FSH.Framework.Core.Exceptions;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.FSH.Modules.People.Contracts.Constants;
using Villsource.FSH.Modules.People.Contracts.v1.PositionAssignments;
using Villsource.FSH.Modules.People.Data;
using Villsource.FSH.Modules.People.Features.v1.PositionAssignments.Mappers;
using Villsource.FSH.Modules.People.Services;

namespace Villsource.FSH.Modules.People.Features.v1.PositionAssignments.Commands;

public sealed class EndPositionAssignmentCommandHandler(
    PeopleDbContext dbContext,
    IWorkforceTransactionRecorder transactionRecorder)
    : IRequestHandler<EndPositionAssignmentCommand, string>
{
    public async ValueTask<string> Handle(EndPositionAssignmentCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var assignment = await dbContext.PositionAssignments
            .FirstOrDefaultAsync(a => a.ReferenceId == request.AssignmentRefId.Trim(), cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Position assignment '{request.AssignmentRefId}' was not found.");

        var wr = await dbContext.WorkRelationships
            .Include(w => w.Person)
            .FirstOrDefaultAsync(w => w.Id == assignment.WorkRelationshipId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException("Owning work relationship was not found.");

        var before = assignment.ToSnapshot();
        assignment.End(request.EffectiveToUtc, wr.ReferenceId, wr.Person!.ReferenceId, request.Reason);

        var actionType = assignment.AssignmentType == PositionAssignmentType.Acting.Key
            ? WorkforceActionType.ActingEnded
            : WorkforceActionType.PositionAssignmentEnded;

        transactionRecorder.CreateEntry(
            personId: wr.PersonId,
            personRefId: wr.Person.ReferenceId,
            actionType: actionType,
            summary: $"Ended '{assignment.AssignmentType}' seat '{assignment.PositionCode}' effective '{assignment.EffectiveTo:yyyy-MM-dd}'",
            effectiveDateUtc: assignment.EffectiveTo!.Value,
            workRelationshipId: wr.Id,
            workRelationshipRefId: wr.ReferenceId,
            legalEntityRefId: wr.LegalEntityRefId,
            reasonCode: request.Reason,
            sourceChannel: request.SourceChannel,
            sourceDocumentRef: request.SourceDocumentRef,
            approvedByUserId: request.ApprovedByUserId,
            beforeSnapshot: before,
            afterSnapshot: assignment.ToSnapshot());

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return assignment.ReferenceId;
    }
}
