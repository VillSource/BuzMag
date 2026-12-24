using Mediator;
using Villsource.BuzMag.Oidc.Contracts.v1;

namespace Villsource.BuzMag.Oidc.Features.v1;

public class PingCommandHandler : ICommandHandler<PingCommand, string>
{
    public ValueTask<string> Handle(PingCommand command, CancellationToken cancellationToken)
    {
        return ValueTask.FromResult("Pong.");
    }
}