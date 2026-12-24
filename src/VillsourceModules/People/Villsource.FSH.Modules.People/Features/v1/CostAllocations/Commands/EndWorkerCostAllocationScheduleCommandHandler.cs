using FSH.Framework.Core.Exceptions;
using FSH.Framework.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.FSH.Modules.People.Contracts.Constants;
using Villsource.FSH.Modules.People.Contracts.v1.CostAllocations;
using Villsource.FSH.Modules.People.Data;
using Villsource.FSH.Modules.People.Features.v1.CostAllocations.Specifications;
using Villsource.FSH.Modules.People.Services;

namespace Villsource.FSH.Modules.People.Features.v1.CostAllocations.Commands;

public sealed class EndWorkerCostAllocationScheduleCommandHandler(
    PeopleDbContext dbContext,
    IWorkforceTransactionRecorder transactionRecorder)
    : IRequestHandler<EndWorkerCostAllocationScheduleCommand, string>
{
    public async ValueTask<string> Handle(EndWorkerCostAllocationScheduleCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var schedule = await dbContext.CostAllocationSchedules
            .ApplySpecification(new GetCostAllocationScheduleByRefIdSpec(request.ScheduleRefId))
            .AsTracking()
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Cost allocation schedule '{request.ScheduleRefId}' was not found.");

        var owner = await dbContext.WorkRelationships
            .AsNoTracking()
            .Where(w => w.Id == schedule.WorkRelationshipId)
            .Select(w => new
            {
                w.Id,
                w.ReferenceId,
                w.PersonId,
                w.LegalEntityRefId,
                PersonRefId = w.Person != null ? w.Person.ReferenceId : null
            })
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException("Owning work relationship was not found.");

        if (string.IsNullOrWhiteSpace(owner.PersonRefId))
        {
            throw new NotFoundException($"Person for work relationship '{owner.ReferenceId}' was not found.");
        }

        var before = new { schedule.ReferenceId, schedule.EffectiveFrom, schedule.EffectiveTo };
        schedule.CloseAt(request.EffectiveToUtc, request.Reason);

        transactionRecorder.CreateEntry(
            personId: owner.PersonId,
            personRefId: owner.PersonRefId,
            actionType: WorkforceActionType.CostAllocationChanged,
            summary: $"Ended Cost Center allocation schedule '{schedule.ReferenceId}' at '{schedule.EffectiveTo:yyyy-MM-dd}'",
            effectiveDateUtc: schedule.EffectiveTo!.Value,
            workRelationshipId: owner.Id,
            workRelationshipRefId: owner.ReferenceId,
            legalEntityRefId: owner.LegalEntityRefId,
            reasonCode: request.Reason,
            sourceChannel: request.SourceChannel,
            sourceDocumentRef: request.SourceDocumentRef,
            beforeSnapshot: before,
            afterSnapshot: new { schedule.ReferenceId, schedule.EffectiveFrom, schedule.EffectiveTo });

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return schedule.ReferenceId;
    }
}
