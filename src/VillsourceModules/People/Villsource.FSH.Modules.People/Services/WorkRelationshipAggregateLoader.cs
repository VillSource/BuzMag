using FSH.Framework.Core.Exceptions;
using FSH.Framework.Persistence;
using Microsoft.EntityFrameworkCore;
using Villsource.FSH.Modules.People.Data;
using Villsource.FSH.Modules.People.Domain.WorkRelationships;
using Villsource.FSH.Modules.People.Features.v1.WorkRelationships.Specifications;

namespace Villsource.FSH.Modules.People.Services;

public interface IWorkRelationshipAggregateLoader
{
    Task<WorkRelationship> RequireByRefIdAsync(string workRelationshipRefId, CancellationToken cancellationToken = default);
    Task<WorkRelationship> RequireByIdAsync(Guid workRelationshipId, CancellationToken cancellationToken = default);
}

public sealed class WorkRelationshipAggregateLoader(PeopleDbContext dbContext) : IWorkRelationshipAggregateLoader
{
    public async Task<WorkRelationship> RequireByRefIdAsync(
        string workRelationshipRefId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(workRelationshipRefId);
        var trimmed = workRelationshipRefId.Trim();

        var wr = await dbContext.WorkRelationships
            .ApplySpecification(new GetWorkRelationshipAggregateByRefIdSpec(trimmed))
            .AsTracking()
            .AsSplitQuery()
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Work relationship '{workRelationshipRefId}' was not found.");

        if (wr.Person is null)
        {
            throw new NotFoundException($"Person for work relationship '{workRelationshipRefId}' was not found.");
        }

        return wr;
    }

    public async Task<WorkRelationship> RequireByIdAsync(
        Guid workRelationshipId,
        CancellationToken cancellationToken = default)
    {
        var wr = await dbContext.WorkRelationships
            .ApplySpecification(new GetWorkRelationshipAggregateByIdSpec(workRelationshipId))
            .AsTracking()
            .AsSplitQuery()
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Work relationship '{workRelationshipId}' was not found.");

        if (wr.Person is null)
        {
            throw new NotFoundException($"Person for work relationship '{wr.ReferenceId}' was not found.");
        }

        return wr;
    }
}
