using Mediator;
using Villsource.FSH.Modules.People.Contracts.Services;
using Villsource.FSH.Modules.People.Contracts.Services.Dtos;
using Villsource.FSH.Modules.People.Contracts.v1.PositionAssignments;

namespace Villsource.FSH.Modules.People.Features.v1.PositionAssignments.Queries;

public sealed class GetPositionIncumbentsQueryHandler(IPeopleDirectoryService directoryService)
    : IRequestHandler<GetPositionIncumbentsQuery, IReadOnlyList<PositionIncumbentWorkerDto>>
{
    public async ValueTask<IReadOnlyList<PositionIncumbentWorkerDto>> Handle(
        GetPositionIncumbentsQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        return await directoryService
            .GetPositionIncumbentsAsync(request.PositionRefId, request.IncludeActing, request.AsOfUtc, cancellationToken)
            .ConfigureAwait(false);
    }
}
