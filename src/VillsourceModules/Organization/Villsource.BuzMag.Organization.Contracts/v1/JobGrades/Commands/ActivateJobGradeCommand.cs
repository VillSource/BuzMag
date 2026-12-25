using Mediator;

namespace Villsource.BuzMag.Organization.Contracts.v1.JobGrades.Commands;

public sealed record ActivateJobGradeCommand(string RefId) : IRequest<string>;