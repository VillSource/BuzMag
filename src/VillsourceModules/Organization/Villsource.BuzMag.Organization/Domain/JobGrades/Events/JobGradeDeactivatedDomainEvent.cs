using FSH.Framework.Core.Domain;

namespace Villsource.BuzMag.Organization.Domain.JobGrades.Events
{
    public sealed record JobGradeDeactivatedDomainEvent(
        Guid JobGradeId,
        string Code,
        Guid EventId,
        DateTimeOffset OccurredOnUtc) : DomainEvent(EventId, OccurredOnUtc);
}
