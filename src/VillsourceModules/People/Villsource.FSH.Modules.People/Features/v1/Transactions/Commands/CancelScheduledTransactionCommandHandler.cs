using FSH.Framework.Core.Exceptions;
using FSH.Framework.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.FSH.Modules.People.Contracts.Constants;
using Villsource.FSH.Modules.People.Contracts.v1.Transactions;
using Villsource.FSH.Modules.People.Data;
using Villsource.FSH.Modules.People.Features.v1.Transactions.Specifications;
using Villsource.FSH.Modules.People.Services;

namespace Villsource.FSH.Modules.People.Features.v1.Transactions.Commands;

public sealed class CancelScheduledTransactionCommandHandler(
    PeopleDbContext dbContext,
    IWorkforceTransactionRecorder transactionRecorder)
    : IRequestHandler<CancelScheduledTransactionCommand, string>
{
    public async ValueTask<string> Handle(CancelScheduledTransactionCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var targetTx = await dbContext.WorkforceTransactions
            .ApplySpecification(new GetWorkforceTransactionByRefIdSpec(request.TransactionRefId))
            .AsTracking()
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Workforce transaction '{request.TransactionRefId}' was not found.");

        targetTx.MarkCancelled();

        var nameSlices = await dbContext.PersonNameHistories
            .Where(n => n.SourceTransactionId == targetTx.Id)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
        foreach (var ns in nameSlices)
        {
            ns.Delete(targetTx.InitiatedByUserId, DateTimeOffset.UtcNow);
        }

        var statusPeriods = await dbContext.WorkRelationshipPeriods
            .Where(p => p.SourceTransactionId == targetTx.Id)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
        foreach (var sp in statusPeriods)
        {
            sp.CancelScheduled();
        }

        var assignments = await dbContext.PositionAssignments
            .Where(a => a.SourceTransactionId == targetTx.Id)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
        foreach (var a in assignments)
        {
            a.CancelScheduled();
        }

        var costSchedules = await dbContext.CostAllocationSchedules
            .Where(c => c.SourceTransactionId == targetTx.Id)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
        foreach (var cs in costSchedules)
        {
            cs.CancelScheduled();
        }

        var reversal = transactionRecorder.CreateEntry(
            personId: targetTx.PersonId,
            personRefId: targetTx.PersonRefId,
            actionType: WorkforceActionType.ScheduledActionCancelled,
            summary: $"Cancelled scheduled '{targetTx.ActionType}' transaction '{targetTx.ReferenceId}'",
            effectiveDateUtc: DateTimeOffset.UtcNow,
            workRelationshipId: targetTx.WorkRelationshipId,
            workRelationshipRefId: targetTx.WorkRelationshipRefId,
            legalEntityRefId: targetTx.LegalEntityRefId,
            reasonCode: request.Reason,
            correctionOfTransactionId: targetTx.Id,
            correctionOfTransactionRefId: targetTx.ReferenceId,
            beforeSnapshot: new { targetTx.ReferenceId, targetTx.ActionType, LifecycleState = TransactionLifecycleState.Scheduled.Key },
            afterSnapshot: new { targetTx.ReferenceId, targetTx.ActionType, targetTx.LifecycleState });

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return reversal.ReferenceId;
    }
}
