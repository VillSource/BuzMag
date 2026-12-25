using Mediator;

namespace Villsource.BuzMag.Organization.Contracts.v1.JobFamilies.Commands;

public sealed record DeleteJobFamilyCommand(string RefId) : IRequest<Unit>;
