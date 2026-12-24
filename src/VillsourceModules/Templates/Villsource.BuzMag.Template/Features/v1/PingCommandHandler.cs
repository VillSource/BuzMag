using Mediator;
using Villsource.BuzMag.Template.Contracts.v1;

namespace Villsource.BuzMag.Template.Features.v1;

public class PingCommandHandler : ICommandHandler<PingCommand, string>
{
    public ValueTask<string> Handle(PingCommand command, CancellationToken cancellationToken)
    {
        return ValueTask.FromResult("Pong.");
    }
}