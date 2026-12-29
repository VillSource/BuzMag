using Mediator;
using Villsource.BuzMag.Workflows.Contracts.v1.NotifyForAction;

namespace Villsource.BuzMag.Workflows.Features.v1.NotifyForAction;

/// <summary>
/// Placeholder handler for <see cref="NotifyForActionRequested"/>.
/// </summary>
public sealed class NotifyForActionRequestedHandler
    : IRequestHandler<NotifyForActionRequested>
{
    public ValueTask<Unit> Handle(
        NotifyForActionRequested request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        return ValueTask.FromResult(Unit.Value);
    }
}
