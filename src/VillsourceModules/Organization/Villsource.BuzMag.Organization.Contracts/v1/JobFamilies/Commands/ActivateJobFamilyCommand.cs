using Mediator;

namespace Villsource.BuzMag.Organization.Contracts.v1.JobFamilies.Commands;

public sealed record ActivateJobFamilyCommand(string RefId) : IRequest<Unit>;
