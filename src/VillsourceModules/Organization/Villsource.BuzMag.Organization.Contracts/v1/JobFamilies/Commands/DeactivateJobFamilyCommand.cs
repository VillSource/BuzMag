using Mediator;

namespace Villsource.BuzMag.Organization.Contracts.v1.JobFamilies.Commands;

public sealed record DeactivateJobFamilyCommand(string RefId) : IRequest<Unit>;
