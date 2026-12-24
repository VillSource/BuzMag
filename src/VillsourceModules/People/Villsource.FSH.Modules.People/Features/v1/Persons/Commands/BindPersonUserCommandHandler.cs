using FSH.Framework.Core.Exceptions;
using FSH.Modules.Identity.Contracts.Services;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.FSH.Modules.People.Contracts.Constants;
using Villsource.FSH.Modules.People.Contracts.v1.Persons;
using Villsource.FSH.Modules.People.Data;
using Villsource.FSH.Modules.People.Services;

namespace Villsource.FSH.Modules.People.Features.v1.Persons.Commands;

public sealed class BindPersonUserCommandHandler(
    PeopleDbContext dbContext,
    IUserService userService,
    IWorkforceTransactionRecorder transactionRecorder)
    : IRequestHandler<BindPersonUserCommand, string>
{
    public async ValueTask<string> Handle(BindPersonUserCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var person = await dbContext.Persons
            .FirstOrDefaultAsync(p => p.ReferenceId == request.PersonRefId.Trim(), cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Person '{request.PersonRefId}' was not found.");

        var normUserId = await PersonUserBindingGuard
            .EnsureUserCanBindAsync(dbContext, userService, request.UserId, person.Id, cancellationToken)
            .ConfigureAwait(false);

        var previousUserId = person.UserId;
        if (person.BindUser(normUserId))
        {
            transactionRecorder.CreateEntry(
                personId: person.Id,
                personRefId: person.ReferenceId,
                actionType: WorkforceActionType.UserBound,
                summary: $"Bound Identity user '{normUserId}'",
                effectiveDateUtc: DateTimeOffset.UtcNow,
                reasonCode: request.Reason,
                beforeSnapshot: new { UserId = previousUserId },
                afterSnapshot: new { UserId = person.UserId });

            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }

        return person.ReferenceId;
    }
}
