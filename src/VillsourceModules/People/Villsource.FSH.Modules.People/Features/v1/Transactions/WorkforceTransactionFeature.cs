using System.Linq.Expressions;
using FluentValidation;
using FSH.Framework.Core.Exceptions;
using FSH.Framework.Persistence;
using FSH.Framework.Shared.Identity.Authorization;
using FSH.Framework.Shared.Persistence;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Villsource.FSH.Modules.People.Contracts.Authorization;
using Villsource.FSH.Modules.People.Contracts.Constants;
using Villsource.FSH.Modules.People.Contracts.v1.Transactions;
using Villsource.FSH.Modules.People.Data;
using Villsource.FSH.Modules.People.Domain.Transactions;
using Villsource.FSH.Modules.People.Services;
using Villsource.Tool.UniqueKey;

namespace Villsource.FSH.Modules.People.Features.v1.Transactions;

// ── Validators ────────────────────────────────────────────────────────────────

public sealed class CancelScheduledTransactionCommandValidator : AbstractValidator<CancelScheduledTransactionCommand>
{
    public CancelScheduledTransactionCommandValidator()
    {
        RuleFor(x => x.TransactionRefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
    }
}

public sealed class SearchWorkforceTransactionsQueryValidator : AbstractValidator<SearchWorkforceTransactionsQuery>
{
    public SearchWorkforceTransactionsQueryValidator()
    {
        RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1).When(x => x.PageNumber.HasValue);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 200).When(x => x.PageSize.HasValue);
        RuleFor(x => x.ActionType)
            .Must(WorkforceActionType.IsValidKey)
            .When(x => !string.IsNullOrWhiteSpace(x.ActionType));
        RuleFor(x => x.LifecycleState)
            .Must(TransactionLifecycleState.IsValidKey)
            .When(x => !string.IsNullOrWhiteSpace(x.LifecycleState));
    }
}

// ── Command Handler ───────────────────────────────────────────────────────────

public sealed class CancelScheduledTransactionCommandHandler(
    PeopleDbContext dbContext,
    IWorkforceTransactionRecorder transactionRecorder)
    : IRequestHandler<CancelScheduledTransactionCommand, string>
{
    public async ValueTask<string> Handle(CancelScheduledTransactionCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var targetTx = await dbContext.WorkforceTransactions
            .FirstOrDefaultAsync(t => t.ReferenceId == request.TransactionRefId.Trim(), cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Workforce transaction '{request.TransactionRefId}' was not found.");

        targetTx.MarkCancelled();

        // Cancel any relational effective slices spawned by this scheduled transaction
        var nameSlices = await dbContext.PersonNameHistories
            .Where(n => n.SourceTransactionId == targetTx.Id)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
        foreach (var ns in nameSlices)
        {
            ns.Delete(targetTx.InitiatedByUserId, DateTimeOffset.UtcNow);
        }

        var statusPeriods = await dbContext.WorkRelationshipPeriods
            .Where(p => p.SourceTransactionId == targetTx.Id)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
        foreach (var sp in statusPeriods)
        {
            sp.CancelScheduled();
        }

        var assignments = await dbContext.PositionAssignments
            .Where(a => a.SourceTransactionId == targetTx.Id)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
        foreach (var a in assignments)
        {
            a.CancelScheduled();
        }

        var costSchedules = await dbContext.CostAllocationSchedules
            .Where(c => c.SourceTransactionId == targetTx.Id)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
        foreach (var cs in costSchedules)
        {
            cs.CancelScheduled();
        }

        var reversal = transactionRecorder.CreateEntry(
            personId: targetTx.PersonId,
            personRefId: targetTx.PersonRefId,
            actionType: WorkforceActionType.ScheduledActionCancelled,
            summary: $"Cancelled scheduled '{targetTx.ActionType}' transaction '{targetTx.ReferenceId}'",
            effectiveDateUtc: DateTimeOffset.UtcNow,
            workRelationshipId: targetTx.WorkRelationshipId,
            workRelationshipRefId: targetTx.WorkRelationshipRefId,
            legalEntityRefId: targetTx.LegalEntityRefId,
            reasonCode: request.Reason,
            correctionOfTransactionId: targetTx.Id,
            correctionOfTransactionRefId: targetTx.ReferenceId,
            beforeSnapshot: new { targetTx.ReferenceId, targetTx.ActionType, LifecycleState = TransactionLifecycleState.Scheduled.Key },
            afterSnapshot: new { targetTx.ReferenceId, targetTx.ActionType, targetTx.LifecycleState });

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return reversal.ReferenceId;
    }
}

// ── Query Handlers & Specification ────────────────────────────────────────────

public sealed class SearchWorkforceTransactionsSpec : Specification<WorkforceTransaction, WorkforceTransactionSummaryDto>
{
    private static readonly IReadOnlyDictionary<string, Expression<Func<WorkforceTransaction, object>>> SortMappings =
        new Dictionary<string, Expression<Func<WorkforceTransaction, object>>>(StringComparer.OrdinalIgnoreCase)
        {
            ["effectiveDateUtc"] = t => t.EffectiveDateUtc,
            ["recordedOnUtc"] = t => t.RecordedOnUtc,
            ["actionType"] = t => t.ActionType,
            ["lifecycleState"] = t => t.LifecycleState
        };

    public SearchWorkforceTransactionsSpec(SearchWorkforceTransactionsQuery request)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!string.IsNullOrWhiteSpace(request.PersonRefId))
        {
            var pRef = request.PersonRefId.Trim();
            Where(t => t.PersonRefId == pRef);
        }

        if (!string.IsNullOrWhiteSpace(request.WorkRelationshipRefId))
        {
            var wRef = request.WorkRelationshipRefId.Trim();
            Where(t => t.WorkRelationshipRefId == wRef);
        }

        if (!string.IsNullOrWhiteSpace(request.LegalEntityRefId))
        {
            var leRef = request.LegalEntityRefId.Trim();
            Where(t => t.LegalEntityRefId == leRef);
        }

        if (!string.IsNullOrWhiteSpace(request.ActionType))
        {
            var at = WorkforceActionType.FromKey(request.ActionType).Key;
            Where(t => t.ActionType == at);
        }

        if (!string.IsNullOrWhiteSpace(request.LifecycleState))
        {
            var ls = TransactionLifecycleState.FromKey(request.LifecycleState).Key;
            Where(t => t.LifecycleState == ls);
        }

        if (request.EffectiveFromUtc.HasValue)
        {
            var from = request.EffectiveFromUtc.Value.ToUniversalTime();
            Where(t => t.EffectiveDateUtc >= from);
        }

        if (request.EffectiveToUtc.HasValue)
        {
            var to = request.EffectiveToUtc.Value.ToUniversalTime();
            Where(t => t.EffectiveDateUtc <= to);
        }

        if (!string.IsNullOrWhiteSpace(request.Keyword))
        {
            var kw = request.Keyword.Trim();
            Where(t =>
                EF.Functions.ILike(t.Summary, $"%{kw}%") ||
                (t.ReasonCode != null && EF.Functions.ILike(t.ReasonCode, $"%{kw}%")) ||
                (t.SourceDocumentRef != null && EF.Functions.ILike(t.SourceDocumentRef, $"%{kw}%")));
        }

        ApplySortingOverride(
            sortExpression: request.Sort,
            applyDefaultOrdering: () => OrderByDescending(t => t.RecordedOnUtc),
            sortMappings: SortMappings);

        Select(t => new WorkforceTransactionSummaryDto(
            t.ReferenceId,
            t.PersonRefId,
            t.WorkRelationshipRefId,
            t.LegalEntityRefId,
            t.ActionType,
            t.LifecycleState,
            t.ReasonCode,
            t.Summary,
            t.EffectiveDateUtc,
            t.RecordedOnUtc,
            t.SourceChannel,
            t.SourceDocumentRef,
            t.InitiatedByUserId,
            t.ApprovedByUserId,
            t.CorrectionOfTransactionRefId));
    }
}

public sealed class SearchWorkforceTransactionsQueryHandler(PeopleDbContext dbContext)
    : IRequestHandler<SearchWorkforceTransactionsQuery, PagedResponse<WorkforceTransactionSummaryDto>>
{
    public async ValueTask<PagedResponse<WorkforceTransactionSummaryDto>> Handle(
        SearchWorkforceTransactionsQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        return await dbContext.WorkforceTransactions
            .ApplySpecification(new SearchWorkforceTransactionsSpec(request))
            .ToPagedResponseAsync(request, cancellationToken)
            .ConfigureAwait(false);
    }
}

public sealed class GetPersonTimelineQueryHandler(PeopleDbContext dbContext)
    : IRequestHandler<GetPersonTimelineQuery, IReadOnlyList<WorkforceTransactionSummaryDto>>
{
    public async ValueTask<IReadOnlyList<WorkforceTransactionSummaryDto>> Handle(
        GetPersonTimelineQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var pRef = request.PersonRefId.Trim();
        var exists = await dbContext.Persons
            .AsNoTracking()
            .AnyAsync(p => p.ReferenceId == pRef, cancellationToken)
            .ConfigureAwait(false);

        if (!exists)
        {
            throw new NotFoundException($"Person '{request.PersonRefId}' was not found.");
        }

        IQueryable<WorkforceTransaction> query = dbContext.WorkforceTransactions
            .AsNoTracking()
            .Where(t => t.PersonRefId == pRef);

        if (!string.IsNullOrWhiteSpace(request.WorkRelationshipRefId))
        {
            var wrRef = request.WorkRelationshipRefId.Trim();
            query = query.Where(t => t.WorkRelationshipRefId == wrRef);
        }

        return await query
            .OrderByDescending(t => t.EffectiveDateUtc)
            .ThenByDescending(t => t.RecordedOnUtc)
            .Select(t => new WorkforceTransactionSummaryDto(
                t.ReferenceId,
                t.PersonRefId,
                t.WorkRelationshipRefId,
                t.LegalEntityRefId,
                t.ActionType,
                t.LifecycleState,
                t.ReasonCode,
                t.Summary,
                t.EffectiveDateUtc,
                t.RecordedOnUtc,
                t.SourceChannel,
                t.SourceDocumentRef,
                t.InitiatedByUserId,
                t.ApprovedByUserId,
                t.CorrectionOfTransactionRefId))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }
}

public sealed class GetWorkforceTransactionByRefIdQueryHandler(PeopleDbContext dbContext)
    : IRequestHandler<GetWorkforceTransactionByRefIdQuery, WorkforceTransactionDetailDto>
{
    public async ValueTask<WorkforceTransactionDetailDto> Handle(
        GetWorkforceTransactionByRefIdQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var t = await dbContext.WorkforceTransactions
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.ReferenceId == request.TransactionRefId.Trim(), cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Workforce transaction '{request.TransactionRefId}' was not found.");

        return new WorkforceTransactionDetailDto(
            t.ReferenceId,
            t.PersonRefId,
            t.WorkRelationshipRefId,
            t.LegalEntityRefId,
            t.ActionType,
            t.LifecycleState,
            t.ReasonCode,
            t.Summary,
            t.Notes,
            t.EffectiveDateUtc,
            t.RecordedOnUtc,
            t.SourceChannel,
            t.SourceDocumentRef,
            t.InitiatedByUserId,
            t.ApprovedByUserId,
            t.CorrectionOfTransactionRefId,
            t.BeforeSnapshotJson,
            t.AfterSnapshotJson);
    }
}

// ── Endpoints ─────────────────────────────────────────────────────────────────

public static class WorkforceTransactionEndpoints
{
    public static IEndpointRouteBuilder MapWorkforceTransactionEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/transactions")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/", async (
                [AsParameters] SearchWorkforceTransactionsQuery query,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(query, cancellationToken).ConfigureAwait(false)))
            .RequirePermission(PeoplePermissions.WorkforceTransactions.View)
            .WithName("SearchWorkforceTransactions")
            .WithSummary("Search immutable bitemporal workforce transaction ledger")
            .Produces<PagedResponse<WorkforceTransactionSummaryDto>>(StatusCodes.Status200OK)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest);

        group.MapGet("/{transactionRefId}", async (
                string transactionRefId,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(new GetWorkforceTransactionByRefIdQuery(transactionRefId), cancellationToken).ConfigureAwait(false)))
            .RequirePermission(PeoplePermissions.WorkforceTransactions.View)
            .WithName("GetWorkforceTransactionByRefId")
            .WithSummary("Get workforce transaction detail including before/after JSON snapshots")
            .Produces<WorkforceTransactionDetailDto>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapGet("/by-person/{personRefId}/timeline", async (
                string personRefId,
                string? workRelationshipRefId,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(new GetPersonTimelineQuery(personRefId, workRelationshipRefId), cancellationToken).ConfigureAwait(false)))
            .RequirePermission(PeoplePermissions.WorkforceTransactions.View)
            .WithName("GetPersonTransactionTimeline")
            .WithSummary("Get complete chronological workforce transaction history for a person")
            .Produces<IReadOnlyList<WorkforceTransactionSummaryDto>>(StatusCodes.Status200OK);

        group.MapPost("/{transactionRefId}/cancel-scheduled", async (
                string transactionRefId,
                [FromBody] Persons.ReasonOnlyRequest body,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(new CancelScheduledTransactionCommand(transactionRefId, body.Reason), cancellationToken).ConfigureAwait(false)))
            .RequirePermission(PeoplePermissions.WorkforceTransactions.CancelScheduled)
            .WithName("CancelScheduledWorkforceTransaction")
            .WithSummary("Cancel a future-dated scheduled workforce transaction and revert its pending slices")
            .Produces<string>(StatusCodes.Status200OK);

        return app;
    }
}
