using Mediator;

namespace Villsource.BuzMag.Organization.Contracts.v1.Jobs.Commands;

public sealed record DeactivateJobCommand(string RefId) : IRequest<string>;