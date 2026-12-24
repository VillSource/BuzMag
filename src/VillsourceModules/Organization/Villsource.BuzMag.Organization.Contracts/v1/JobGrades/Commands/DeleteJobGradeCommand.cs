using Mediator;

namespace Villsource.BuzMag.Organization.Contracts.v1.JobGrades.Commands;

public sealed record DeleteJobGradeCommand(string RefId) : IRequest<string>;