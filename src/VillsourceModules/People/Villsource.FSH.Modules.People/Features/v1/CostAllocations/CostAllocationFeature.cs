using FluentValidation;
using FSH.Framework.Core.Exceptions;
using FSH.Framework.Shared.Identity.Authorization;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Villsource.FSH.Modules.People.Contracts.Authorization;
using Villsource.FSH.Modules.People.Contracts.Constants;
using Villsource.FSH.Modules.People.Contracts.Services;
using Villsource.FSH.Modules.People.Contracts.Services.Dtos;
using Villsource.FSH.Modules.People.Contracts.v1.CostAllocations;
using Villsource.FSH.Modules.People.Data;
using Villsource.FSH.Modules.People.Features.v1.WorkRelationships;
using Villsource.FSH.Modules.People.Services;
using Villsource.Tool.UniqueKey;

namespace Villsource.FSH.Modules.People.Features.v1.CostAllocations;

// ── Validators ────────────────────────────────────────────────────────────────

public sealed class ScheduleWorkerCostAllocationCommandValidator : AbstractValidator<ScheduleWorkerCostAllocationCommand>
{
    public ScheduleWorkerCostAllocationCommandValidator()
    {
        RuleFor(x => x.WorkRelationshipRefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
        RuleFor(x => x.EffectiveFromUtc).NotEmpty();
        RuleFor(x => x.EffectiveToUtc)
            .GreaterThan(x => x.EffectiveFromUtc)
            .When(x => x.EffectiveToUtc.HasValue);

        RuleFor(x => x.Lines).NotEmpty();
        RuleForEach(x => x.Lines).ChildRules(line =>
        {
            line.RuleFor(l => l.CostCenterRefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
            line.RuleFor(l => l.Percentage).InclusiveBetween(0.01m, 100.00m);
        });

        RuleFor(x => x.Lines)
            .Must(lines => lines is not null && lines.Sum(l => decimal.Round(l.Percentage, 2)) == 100.00m)
            .WithMessage("Cost Center allocation lines must sum to exactly 100.00%.");
    }
}

public sealed class EndWorkerCostAllocationScheduleCommandValidator : AbstractValidator<EndWorkerCostAllocationScheduleCommand>
{
    public EndWorkerCostAllocationScheduleCommandValidator()
    {
        RuleFor(x => x.ScheduleRefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
        RuleFor(x => x.EffectiveToUtc).NotEmpty();
    }
}

// ── Command Handlers ──────────────────────────────────────────────────────────

public sealed class ScheduleWorkerCostAllocationCommandHandler(
    PeopleDbContext dbContext,
    IOrganizationReferenceValidator orgValidator,
    IWorkforceTransactionRecorder transactionRecorder)
    : IRequestHandler<ScheduleWorkerCostAllocationCommand, string>
{
    public async ValueTask<string> Handle(ScheduleWorkerCostAllocationCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var wr = await RehireWorkerCommandHandler
            .LoadWorkRelationshipAggregateAsync(dbContext, request.WorkRelationshipRefId, cancellationToken)
            .ConfigureAwait(false);

        var resolvedLines = new List<(string CostCenterRefId, string CostCenterCode, decimal Percentage)>(request.Lines.Count);
        foreach (var line in request.Lines)
        {
            var cc = await orgValidator
                .RequireActiveCostCenterInLegalEntityAsync(line.CostCenterRefId, wr.LegalEntityRefId, cancellationToken)
                .ConfigureAwait(false);

            resolvedLines.Add((cc.RefId, cc.Code, line.Percentage));
        }

        var prevSchedule = wr.GetCostAllocationAsOf(request.EffectiveFromUtc);
        var beforeSnapshot = prevSchedule is null
            ? null
            : new
            {
                prevSchedule.ReferenceId,
                prevSchedule.EffectiveFrom,
                prevSchedule.EffectiveTo,
                Lines = prevSchedule.Lines.Select(l => new { l.CostCenterCode, l.Percentage }).ToList()
            };

        var created = wr.ScheduleCostAllocation(
            personRefId: wr.Person!.ReferenceId,
            effectiveFromUtc: request.EffectiveFromUtc,
            effectiveToUtc: request.EffectiveToUtc,
            lines: resolvedLines,
            reason: request.Reason);

        var tx = transactionRecorder.CreateEntry(
            personId: wr.PersonId,
            personRefId: wr.Person.ReferenceId,
            actionType: WorkforceActionType.CostAllocationChanged,
            summary: $"Scheduled Cost Center split ({string.Join(", ", created.Lines.Select(l => $"{l.CostCenterCode}:{l.Percentage:0.##}%"))})",
            effectiveDateUtc: created.EffectiveFrom,
            workRelationshipId: wr.Id,
            workRelationshipRefId: wr.ReferenceId,
            legalEntityRefId: wr.LegalEntityRefId,
            reasonCode: request.Reason,
            sourceChannel: request.SourceChannel,
            sourceDocumentRef: request.SourceDocumentRef,
            approvedByUserId: request.ApprovedByUserId,
            beforeSnapshot: beforeSnapshot,
            afterSnapshot: new
            {
                created.ReferenceId,
                created.EffectiveFrom,
                created.EffectiveTo,
                Lines = created.Lines.Select(l => new { l.CostCenterCode, l.Percentage }).ToList()
            });

        created.AttachTransaction(tx.Id);

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return created.ReferenceId;
    }
}

public sealed class EndWorkerCostAllocationScheduleCommandHandler(
    PeopleDbContext dbContext,
    IWorkforceTransactionRecorder transactionRecorder)
    : IRequestHandler<EndWorkerCostAllocationScheduleCommand, string>
{
    public async ValueTask<string> Handle(EndWorkerCostAllocationScheduleCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var schedule = await dbContext.CostAllocationSchedules
            .Include(s => s.Lines)
            .FirstOrDefaultAsync(s => s.ReferenceId == request.ScheduleRefId.Trim(), cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Cost allocation schedule '{request.ScheduleRefId}' was not found.");

        var wr = await dbContext.WorkRelationships
            .Include(w => w.Person)
            .FirstOrDefaultAsync(w => w.Id == schedule.WorkRelationshipId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException("Owning work relationship was not found.");

        var before = new { schedule.ReferenceId, schedule.EffectiveFrom, schedule.EffectiveTo };
        schedule.CloseAt(request.EffectiveToUtc, request.Reason);

        transactionRecorder.CreateEntry(
            personId: wr.PersonId,
            personRefId: wr.Person!.ReferenceId,
            actionType: WorkforceActionType.CostAllocationChanged,
            summary: $"Ended Cost Center allocation schedule '{schedule.ReferenceId}' at '{schedule.EffectiveTo:yyyy-MM-dd}'",
            effectiveDateUtc: schedule.EffectiveTo!.Value,
            workRelationshipId: wr.Id,
            workRelationshipRefId: wr.ReferenceId,
            legalEntityRefId: wr.LegalEntityRefId,
            reasonCode: request.Reason,
            sourceChannel: request.SourceChannel,
            sourceDocumentRef: request.SourceDocumentRef,
            beforeSnapshot: before,
            afterSnapshot: new { schedule.ReferenceId, schedule.EffectiveFrom, schedule.EffectiveTo });

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return schedule.ReferenceId;
    }
}

// ── Query Handlers ────────────────────────────────────────────────────────────

public sealed class GetWorkerCostAllocationHistoryQueryHandler(PeopleDbContext dbContext)
    : IRequestHandler<GetWorkerCostAllocationHistoryQuery, IReadOnlyList<CostAllocationScheduleDto>>
{
    public async ValueTask<IReadOnlyList<CostAllocationScheduleDto>> Handle(
        GetWorkerCostAllocationHistoryQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var utc = (request.AsOfUtc ?? DateTimeOffset.UtcNow).ToUniversalTime();

        var wr = await dbContext.WorkRelationships
            .AsNoTracking()
            .Include(w => w.Person)
            .Include(w => w.CostAllocationSchedules)
                .ThenInclude(s => s.Lines)
            .FirstOrDefaultAsync(w => w.ReferenceId == request.WorkRelationshipRefId.Trim(), cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Work relationship '{request.WorkRelationshipRefId}' was not found.");

        var personRef = wr.Person?.ReferenceId ?? string.Empty;

        return wr.CostAllocationSchedules
            .Where(s => !s.IsDeleted && (!s.EffectiveTo.HasValue || s.EffectiveTo.Value > s.EffectiveFrom))
            .OrderByDescending(s => s.EffectiveFrom)
            .Select(s => new CostAllocationScheduleDto(
                ReferenceId: s.ReferenceId,
                WorkRelationshipRefId: wr.ReferenceId,
                PersonRefId: personRef,
                EffectiveFrom: s.EffectiveFrom,
                EffectiveTo: s.EffectiveTo,
                IsEffectiveAtEvaluatedTime: s.IsEffectiveAt(utc),
                Reason: s.Reason,
                SourceTransactionId: s.SourceTransactionId,
                Lines: s.Lines
                    .Where(l => !l.IsDeleted)
                    .OrderByDescending(l => l.Percentage)
                    .Select(l => new CostAllocationLineDto(l.CostCenterRefId, l.CostCenterCode, l.Percentage))
                    .ToList()))
            .ToList();
    }
}

public sealed class ResolveEffectiveWorkerCostingQueryHandler(IWorkerCostingResolver costingResolver)
    : IRequestHandler<ResolveEffectiveWorkerCostingQuery, WorkerEffectiveCostingDto>
{
    public async ValueTask<WorkerEffectiveCostingDto> Handle(
        ResolveEffectiveWorkerCostingQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        return await costingResolver
            .ResolveWorkerCostAllocationsAsync(request.WorkRelationshipRefId, request.AsOfUtc, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Work relationship '{request.WorkRelationshipRefId}' was not found.");
    }
}

// ── Endpoints ─────────────────────────────────────────────────────────────────

public sealed record EndCostScheduleBody(DateTimeOffset EffectiveToUtc, string? Reason = null);

public static class CostAllocationEndpoints
{
    public static IEndpointRouteBuilder MapCostAllocationEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/cost-allocations")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/by-work-relationship/{workRelationshipRefId}", async (
                string workRelationshipRefId,
                DateTimeOffset? asOfUtc,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(new GetWorkerCostAllocationHistoryQuery(workRelationshipRefId, asOfUtc), cancellationToken).ConfigureAwait(false)))
            .RequirePermission(PeoplePermissions.CostAllocations.View)
            .WithName("GetWorkerCostAllocationHistory")
            .WithSummary("Get effective-dated Cost Center split schedule history for a worker")
            .Produces<IReadOnlyList<CostAllocationScheduleDto>>(StatusCodes.Status200OK);

        group.MapGet("/by-work-relationship/{workRelationshipRefId}/effective", async (
                string workRelationshipRefId,
                DateTimeOffset? asOfUtc,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(new ResolveEffectiveWorkerCostingQuery(workRelationshipRefId, asOfUtc), cancellationToken).ConfigureAwait(false)))
            .RequirePermission(PeoplePermissions.CostAllocations.View)
            .WithName("ResolveEffectiveWorkerCosting")
            .WithSummary("Resolve effective Cost Center percentage distribution at asOfUtc (with automatic primary Position fallback)")
            .Produces<WorkerEffectiveCostingDto>(StatusCodes.Status200OK);

        group.MapPost("/", async (
                [FromBody] ScheduleWorkerCostAllocationCommand command,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(command, cancellationToken).ConfigureAwait(false)))
            .RequirePermission(PeoplePermissions.CostAllocations.Manage)
            .WithName("ScheduleWorkerCostAllocation")
            .WithSummary("Schedule an effective-dated 100% Cost Center split for a worker")
            .Produces<string>(StatusCodes.Status200OK);

        group.MapPost("/{scheduleRefId}/end", async (
                string scheduleRefId,
                [FromBody] EndCostScheduleBody body,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(
                    new EndWorkerCostAllocationScheduleCommand(scheduleRefId, body.EffectiveToUtc, body.Reason),
                    cancellationToken).ConfigureAwait(false)))
            .RequirePermission(PeoplePermissions.CostAllocations.Manage)
            .WithName("EndWorkerCostAllocationSchedule")
            .WithSummary("Close an active or scheduled Cost Center allocation schedule")
            .Produces<string>(StatusCodes.Status200OK);

        return app;
    }
}
