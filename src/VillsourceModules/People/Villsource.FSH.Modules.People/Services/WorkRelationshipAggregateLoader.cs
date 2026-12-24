using FSH.Framework.Core.Exceptions;
using FSH.Framework.Persistence;
using Microsoft.EntityFrameworkCore;
using Villsource.FSH.Modules.People.Data;
using Villsource.FSH.Modules.People.Domain.WorkRelationships;
using Villsource.FSH.Modules.People.Features.v1.WorkRelationships.Specifications;

namespace Villsource.FSH.Modules.People.Services;

[Flags]
public enum WorkRelationshipLoadInclude
{
    None = 0,
    Periods = 1 << 0,
    PositionAssignments = 1 << 1,
    CostAllocations = 1 << 2,
    All = Periods | PositionAssignments | CostAllocations
}

public interface IWorkRelationshipAggregateLoader
{
    Task<WorkRelationship> RequireByRefIdAsync(
        string workRelationshipRefId,
        WorkRelationshipLoadInclude includes = WorkRelationshipLoadInclude.All,
        CancellationToken cancellationToken = default);

    Task<WorkRelationship> RequireByIdAsync(
        Guid workRelationshipId,
        WorkRelationshipLoadInclude includes = WorkRelationshipLoadInclude.All,
        CancellationToken cancellationToken = default);
}

public sealed class WorkRelationshipAggregateLoader(PeopleDbContext dbContext) : IWorkRelationshipAggregateLoader
{
    public async Task<WorkRelationship> RequireByRefIdAsync(
        string workRelationshipRefId,
        WorkRelationshipLoadInclude includes = WorkRelationshipLoadInclude.All,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(workRelationshipRefId);
        var trimmed = workRelationshipRefId.Trim();

        IQueryable<WorkRelationship> query = dbContext.WorkRelationships
            .ApplySpecification(new GetWorkRelationshipAggregateByRefIdSpec(trimmed, includes))
            .AsTracking();

        if (HasMultipleCollections(includes))
        {
            query = query.AsSplitQuery();
        }

        var wr = await query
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
        WorkRelationshipLoadInclude includes = WorkRelationshipLoadInclude.All,
        CancellationToken cancellationToken = default)
    {
        IQueryable<WorkRelationship> query = dbContext.WorkRelationships
            .ApplySpecification(new GetWorkRelationshipAggregateByIdSpec(workRelationshipId, includes))
            .AsTracking();

        if (HasMultipleCollections(includes))
        {
            query = query.AsSplitQuery();
        }

        var wr = await query
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Work relationship '{workRelationshipId}' was not found.");

        if (wr.Person is null)
        {
            throw new NotFoundException($"Person for work relationship '{wr.ReferenceId}' was not found.");
        }

        return wr;
    }

    private static bool HasMultipleCollections(WorkRelationshipLoadInclude includes)
    {
        int count = 0;
        if (includes.HasFlag(WorkRelationshipLoadInclude.Periods)) count++;
        if (includes.HasFlag(WorkRelationshipLoadInclude.PositionAssignments)) count++;
        if (includes.HasFlag(WorkRelationshipLoadInclude.CostAllocations)) count++;
        return count > 1;
    }
}
