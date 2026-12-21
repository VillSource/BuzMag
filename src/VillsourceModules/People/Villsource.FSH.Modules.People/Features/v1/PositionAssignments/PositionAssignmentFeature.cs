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
using Villsource.FSH.Modules.People.Contracts.v1.PositionAssignments;
using Villsource.FSH.Modules.People.Data;
using Villsource.FSH.Modules.People.Domain.PositionAssignments;
using Villsource.FSH.Modules.People.Features.v1.WorkRelationships;
using Villsource.FSH.Modules.People.Jobs;
using Villsource.FSH.Modules.People.Services;
using Villsource.Tool.UniqueKey;

namespace Villsource.FSH.Modules.People.Features.v1.PositionAssignments;

// ── Validators ────────────────────────────────────────────────────────────────

public sealed class AssignWorkerPositionCommandValidator : AbstractValidator<AssignWorkerPositionCommand>
{
    public AssignWorkerPositionCommandValidator()
    {
        RuleFor(x => x.WorkRelationshipRefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
        RuleFor(x => x.PositionRefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
        RuleFor(x => x.AssignmentType)
            .NotEmpty()
            .Must(PositionAssignmentType.IsValidKey)
            .WithMessage($"AssignmentType must be one of: {PositionAssignmentType.AllowedKeysDescription}.");
        RuleFor(x => x.FtePercentage)
            .InclusiveBetween(PositionAssignmentRules.MinFte, PositionAssignmentRules.MaxSingleSeatFte);
        RuleFor(x => x.EffectiveFromUtc).NotEmpty();
        RuleFor(x => x.EffectiveToUtc)
            .GreaterThan(x => x.EffectiveFromUtc)
            .When(x => x.EffectiveToUtc.HasValue);
    }
}

public sealed class TransferWorkerPrimaryPositionCommandValidator : AbstractValidator<TransferWorkerPrimaryPositionCommand>
{
    public TransferWorkerPrimaryPositionCommandValidator()
    {
        RuleFor(x => x.WorkRelationshipRefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
        RuleFor(x => x.NewPositionRefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
        RuleFor(x => x.EffectiveDateUtc).NotEmpty();
        RuleFor(x => x.FtePercentage)
            .InclusiveBetween(PositionAssignmentRules.MinFte, PositionAssignmentRules.MaxSingleSeatFte);
    }
}

public sealed class UpdatePositionAssignmentCommandValidator : AbstractValidator<UpdatePositionAssignmentCommand>
{
    public UpdatePositionAssignmentCommandValidator()
    {
        RuleFor(x => x.AssignmentRefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
        RuleFor(x => x.EffectiveFromUtc).NotEmpty();
        RuleFor(x => x.EffectiveToUtc)
            .GreaterThan(x => x.EffectiveFromUtc)
            .When(x => x.EffectiveToUtc.HasValue);
        RuleFor(x => x.FtePercentage)
            .InclusiveBetween(PositionAssignmentRules.MinFte, PositionAssignmentRules.MaxSingleSeatFte);
    }
}

public sealed class EndPositionAssignmentCommandValidator : AbstractValidator<EndPositionAssignmentCommand>
{
    public EndPositionAssignmentCommandValidator()
    {
        RuleFor(x => x.AssignmentRefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
        RuleFor(x => x.EffectiveToUtc).NotEmpty();
    }
}

// ── Command Handlers ──────────────────────────────────────────────────────────

internal static class AssignmentSnapshotHelper
{
    public static object ToSnapshot(PositionAssignment a) => new
    {
        a.ReferenceId,
        a.PositionRefId,
        a.PositionCode,
        a.PositionTitle,
        a.OrgUnitRefId,
        a.AssignmentType,
        a.IsPrimary,
        a.ConsumesHeadcount,
        a.FtePercentage,
        a.WorkLocationTaxBranchRefId,
        a.EffectiveFrom,
        a.EffectiveTo
    };
}

public sealed class AssignWorkerPositionCommandHandler(
    PeopleDbContext dbContext,
    IOrganizationReferenceValidator orgValidator,
    IWorkforceTransactionRecorder transactionRecorder,
    IPeopleEffectiveStateSyncJob syncJob)
    : IRequestHandler<AssignWorkerPositionCommand, string>
{
    public async ValueTask<string> Handle(AssignWorkerPositionCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var wr = await RehireWorkerCommandHandler
            .LoadWorkRelationshipAggregateAsync(dbContext, request.WorkRelationshipRefId, cancellationToken)
            .ConfigureAwait(false);

        var legalEntity = await orgValidator
            .RequireLegalEntityAsync(wr.LegalEntityRefId, cancellationToken)
            .ConfigureAwait(false);

        var pos = await orgValidator
            .RequireActivePositionInLegalEntityAsync(request.PositionRefId, legalEntity.RefId, cancellationToken)
            .ConfigureAwait(false);

        await orgValidator
            .ValidateOptionalTaxBranchInLegalEntityAsync(legalEntity, request.WorkLocationTaxBranchRefId)
            .ConfigureAwait(false);

        var assignment = wr.AssignPosition(
            personRefId: wr.Person!.ReferenceId,
            orgUnitRefId: pos.OrgUnitRefId!,
            positionRefId: pos.RefId,
            positionCode: pos.Code,
            positionTitle: pos.InternationalTitle,
            assignmentType: request.AssignmentType,
            isPrimary: request.IsPrimary,
            effectiveFromUtc: request.EffectiveFromUtc,
            effectiveToUtc: request.EffectiveToUtc,
            ftePercentage: request.FtePercentage,
            defaultCostCenterRefId: pos.CostCenter?.RefId,
            workLocationTaxBranchRefId: request.WorkLocationTaxBranchRefId ?? pos.WorkLocationTaxBranchRefId,
            reason: request.Reason);

        var actionType = assignment.AssignmentType == PositionAssignmentType.Acting.Key
            ? WorkforceActionType.ActingAssigned
            : WorkforceActionType.PositionAssigned;

        var tx = transactionRecorder.CreateEntry(
            personId: wr.PersonId,
            personRefId: wr.Person.ReferenceId,
            actionType: actionType,
            summary: $"Assigned '{assignment.AssignmentType}' seat '{pos.Code}' ({pos.InternationalTitle})",
            effectiveDateUtc: assignment.EffectiveFrom,
            workRelationshipId: wr.Id,
            workRelationshipRefId: wr.ReferenceId,
            legalEntityRefId: wr.LegalEntityRefId,
            reasonCode: request.Reason,
            sourceChannel: request.SourceChannel,
            sourceDocumentRef: request.SourceDocumentRef,
            approvedByUserId: request.ApprovedByUserId,
            afterSnapshot: AssignmentSnapshotHelper.ToSnapshot(assignment));

        assignment.AttachTransaction(tx.Id);

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        syncJob.TryScheduleAt(assignment.EffectiveFrom);
        return assignment.ReferenceId;
    }
}

public sealed class TransferWorkerPrimaryPositionCommandHandler(
    PeopleDbContext dbContext,
    IOrganizationReferenceValidator orgValidator,
    IWorkforceTransactionRecorder transactionRecorder,
    IPeopleEffectiveStateSyncJob syncJob)
    : IRequestHandler<TransferWorkerPrimaryPositionCommand, string>
{
    public async ValueTask<string> Handle(TransferWorkerPrimaryPositionCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var wr = await RehireWorkerCommandHandler
            .LoadWorkRelationshipAggregateAsync(dbContext, request.WorkRelationshipRefId, cancellationToken)
            .ConfigureAwait(false);

        var legalEntity = await orgValidator
            .RequireLegalEntityAsync(wr.LegalEntityRefId, cancellationToken)
            .ConfigureAwait(false);

        var pos = await orgValidator
            .RequireActivePositionInLegalEntityAsync(request.NewPositionRefId, legalEntity.RefId, cancellationToken)
            .ConfigureAwait(false);

        await orgValidator
            .ValidateOptionalTaxBranchInLegalEntityAsync(legalEntity, request.WorkLocationTaxBranchRefId)
            .ConfigureAwait(false);

        var (closedPrev, newPrimary) = wr.TransferPrimaryPosition(
            personRefId: wr.Person!.ReferenceId,
            newOrgUnitRefId: pos.OrgUnitRefId!,
            newPositionRefId: pos.RefId,
            newPositionCode: pos.Code,
            newPositionTitle: pos.InternationalTitle,
            effectiveDateUtc: request.EffectiveDateUtc,
            ftePercentage: request.FtePercentage,
            newDefaultCostCenterRefId: pos.CostCenter?.RefId,
            workLocationTaxBranchRefId: request.WorkLocationTaxBranchRefId ?? pos.WorkLocationTaxBranchRefId,
            reason: request.Reason);

        var actionType = request.IsPromotion ? WorkforceActionType.Promotion : WorkforceActionType.Transfer;
        var summaryPrefix = request.IsPromotion ? "Promoted" : "Transferred";
        var fromLabel = closedPrev is null ? "unassigned" : closedPrev.PositionCode;

        var tx = transactionRecorder.CreateEntry(
            personId: wr.PersonId,
            personRefId: wr.Person.ReferenceId,
            actionType: actionType,
            summary: $"{summaryPrefix} primary seat from '{fromLabel}' to '{newPrimary.PositionCode}'",
            effectiveDateUtc: newPrimary.EffectiveFrom,
            workRelationshipId: wr.Id,
            workRelationshipRefId: wr.ReferenceId,
            legalEntityRefId: wr.LegalEntityRefId,
            reasonCode: request.Reason,
            sourceChannel: request.SourceChannel,
            sourceDocumentRef: request.SourceDocumentRef,
            approvedByUserId: request.ApprovedByUserId,
            beforeSnapshot: closedPrev is null ? null : AssignmentSnapshotHelper.ToSnapshot(closedPrev),
            afterSnapshot: AssignmentSnapshotHelper.ToSnapshot(newPrimary));

        newPrimary.AttachTransaction(tx.Id);

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        syncJob.TryScheduleAt(newPrimary.EffectiveFrom);
        return newPrimary.ReferenceId;
    }
}

public sealed class UpdatePositionAssignmentCommandHandler(
    PeopleDbContext dbContext,
    IOrganizationReferenceValidator orgValidator,
    IWorkforceTransactionRecorder transactionRecorder)
    : IRequestHandler<UpdatePositionAssignmentCommand, string>
{
    public async ValueTask<string> Handle(UpdatePositionAssignmentCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var assignment = await dbContext.PositionAssignments
            .FirstOrDefaultAsync(a => a.ReferenceId == request.AssignmentRefId.Trim(), cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Position assignment '{request.AssignmentRefId}' was not found.");

        var wr = await RehireWorkerCommandHandler
            .LoadWorkRelationshipAggregateAsync(dbContext, (await dbContext.WorkRelationships.AsNoTracking().Where(w => w.Id == assignment.WorkRelationshipId).Select(w => w.ReferenceId).FirstAsync(cancellationToken).ConfigureAwait(false)), cancellationToken)
            .ConfigureAwait(false);

        if (!string.IsNullOrWhiteSpace(request.WorkLocationTaxBranchRefId))
        {
            var le = await orgValidator.RequireLegalEntityAsync(wr.LegalEntityRefId, cancellationToken).ConfigureAwait(false);
            await orgValidator.ValidateOptionalTaxBranchInLegalEntityAsync(le, request.WorkLocationTaxBranchRefId).ConfigureAwait(false);
        }

        var targetInAggregate = wr.PositionAssignments.First(a => a.Id == assignment.Id);
        if (targetInAggregate.IsPrimary)
        {
            var (utcFrom, utcTo) = PositionAssignmentRules.NormalizeAndValidateWindow(request.EffectiveFromUtc, request.EffectiveToUtc);
            if (wr.PositionAssignments.Any(a => a.Id != targetInAggregate.Id && a.IsPrimary && a.OverlapsWith(utcFrom, utcTo)))
            {
                throw new InvalidOperationException("Updated dates overlap with another primary position assignment on this work relationship.");
            }
        }

        var before = AssignmentSnapshotHelper.ToSnapshot(targetInAggregate);
        if (targetInAggregate.UpdateTerms(
                request.EffectiveFromUtc,
                request.EffectiveToUtc,
                request.FtePercentage,
                request.WorkLocationTaxBranchRefId,
                request.Reason))
        {
            var tx = transactionRecorder.CreateEntry(
                personId: wr.PersonId,
                personRefId: wr.Person!.ReferenceId,
                actionType: WorkforceActionType.PositionAssignmentUpdated,
                summary: $"Updated terms on position assignment '{targetInAggregate.PositionCode}'",
                effectiveDateUtc: targetInAggregate.EffectiveFrom,
                workRelationshipId: wr.Id,
                workRelationshipRefId: wr.ReferenceId,
                legalEntityRefId: wr.LegalEntityRefId,
                reasonCode: request.Reason,
                sourceChannel: request.SourceChannel,
                sourceDocumentRef: request.SourceDocumentRef,
                beforeSnapshot: before,
                afterSnapshot: AssignmentSnapshotHelper.ToSnapshot(targetInAggregate));

            targetInAggregate.AttachTransaction(tx.Id);
            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }

        return targetInAggregate.ReferenceId;
    }
}

public sealed class EndPositionAssignmentCommandHandler(
    PeopleDbContext dbContext,
    IWorkforceTransactionRecorder transactionRecorder)
    : IRequestHandler<EndPositionAssignmentCommand, string>
{
    public async ValueTask<string> Handle(EndPositionAssignmentCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var assignment = await dbContext.PositionAssignments
            .FirstOrDefaultAsync(a => a.ReferenceId == request.AssignmentRefId.Trim(), cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Position assignment '{request.AssignmentRefId}' was not found.");

        var wr = await dbContext.WorkRelationships
            .Include(w => w.Person)
            .FirstOrDefaultAsync(w => w.Id == assignment.WorkRelationshipId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException("Owning work relationship was not found.");

        var before = AssignmentSnapshotHelper.ToSnapshot(assignment);
        assignment.End(request.EffectiveToUtc, wr.ReferenceId, wr.Person!.ReferenceId, request.Reason);

        var actionType = assignment.AssignmentType == PositionAssignmentType.Acting.Key
            ? WorkforceActionType.ActingEnded
            : WorkforceActionType.PositionAssignmentEnded;

        transactionRecorder.CreateEntry(
            personId: wr.PersonId,
            personRefId: wr.Person.ReferenceId,
            actionType: actionType,
            summary: $"Ended '{assignment.AssignmentType}' seat '{assignment.PositionCode}' effective '{assignment.EffectiveTo:yyyy-MM-dd}'",
            effectiveDateUtc: assignment.EffectiveTo!.Value,
            workRelationshipId: wr.Id,
            workRelationshipRefId: wr.ReferenceId,
            legalEntityRefId: wr.LegalEntityRefId,
            reasonCode: request.Reason,
            sourceChannel: request.SourceChannel,
            sourceDocumentRef: request.SourceDocumentRef,
            approvedByUserId: request.ApprovedByUserId,
            beforeSnapshot: before,
            afterSnapshot: AssignmentSnapshotHelper.ToSnapshot(assignment));

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return assignment.ReferenceId;
    }
}

// ── Query Handlers ────────────────────────────────────────────────────────────

public sealed class GetWorkerPositionAssignmentsQueryHandler(PeopleDbContext dbContext)
    : IRequestHandler<GetWorkerPositionAssignmentsQuery, IReadOnlyList<PositionAssignmentDto>>
{
    public async ValueTask<IReadOnlyList<PositionAssignmentDto>> Handle(
        GetWorkerPositionAssignmentsQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var utc = (request.AsOfUtc ?? DateTimeOffset.UtcNow).ToUniversalTime();

        var wr = await dbContext.WorkRelationships
            .AsNoTracking()
            .Include(w => w.Person)
            .Include(w => w.PositionAssignments)
            .FirstOrDefaultAsync(w => w.ReferenceId == request.WorkRelationshipRefId.Trim(), cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Work relationship '{request.WorkRelationshipRefId}' was not found.");

        var personRef = wr.Person?.ReferenceId ?? string.Empty;

        return wr.PositionAssignments
            .Where(a => !a.IsDeleted && (!request.ActiveOnlyAtAsOf || a.IsEffectiveAt(utc)))
            .OrderByDescending(a => a.IsPrimary)
            .ThenByDescending(a => a.EffectiveFrom)
            .Select(a => new PositionAssignmentDto(
                ReferenceId: a.ReferenceId,
                WorkRelationshipRefId: wr.ReferenceId,
                PersonRefId: personRef,
                LegalEntityRefId: a.LegalEntityRefId,
                OrgUnitRefId: a.OrgUnitRefId,
                PositionRefId: a.PositionRefId,
                PositionCode: a.PositionCode,
                PositionTitle: a.PositionTitle,
                DefaultCostCenterRefId: a.DefaultCostCenterRefId,
                WorkLocationTaxBranchRefId: a.WorkLocationTaxBranchRefId,
                AssignmentType: a.AssignmentType,
                IsPrimary: a.IsPrimary,
                ConsumesHeadcount: a.ConsumesHeadcount,
                FtePercentage: a.FtePercentage,
                EffectiveFrom: a.EffectiveFrom,
                EffectiveTo: a.EffectiveTo,
                IsEffectiveAtEvaluatedTime: a.IsEffectiveAt(utc),
                Reason: a.Reason,
                SourceTransactionId: a.SourceTransactionId))
            .ToList();
    }
}

public sealed class GetPositionIncumbentsQueryHandler(IPeopleDirectoryService directoryService)
    : IRequestHandler<GetPositionIncumbentsQuery, IReadOnlyList<PositionIncumbentWorkerDto>>
{
    public async ValueTask<IReadOnlyList<PositionIncumbentWorkerDto>> Handle(
        GetPositionIncumbentsQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        return await directoryService
            .GetPositionIncumbentsAsync(request.PositionRefId, request.IncludeActing, request.AsOfUtc, cancellationToken)
            .ConfigureAwait(false);
    }
}

// ── Endpoints ─────────────────────────────────────────────────────────────────

public sealed record EndAssignmentBody(
    DateTimeOffset EffectiveToUtc,
    string? Reason = null,
    string? ApprovedByUserId = null);

public sealed record UpdateAssignmentBody(
    DateTimeOffset EffectiveFromUtc,
    DateTimeOffset? EffectiveToUtc = null,
    decimal FtePercentage = 100m,
    string? WorkLocationTaxBranchRefId = null,
    string? Reason = null);

public static class PositionAssignmentEndpoints
{
    public static IEndpointRouteBuilder MapPositionAssignmentEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/position-assignments")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/by-work-relationship/{workRelationshipRefId}", async (
                string workRelationshipRefId,
                bool? activeOnly,
                DateTimeOffset? asOfUtc,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(
                    new GetWorkerPositionAssignmentsQuery(workRelationshipRefId, activeOnly ?? false, asOfUtc),
                    cancellationToken).ConfigureAwait(false)))
            .RequirePermission(PeoplePermissions.PositionAssignments.View)
            .WithName("GetWorkerPositionAssignments")
            .WithSummary("Get effective-dated position assignment history for a work relationship")
            .Produces<IReadOnlyList<PositionAssignmentDto>>(StatusCodes.Status200OK);

        group.MapGet("/by-position/{positionRefId}/incumbents", async (
                string positionRefId,
                bool? includeActing,
                DateTimeOffset? asOfUtc,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(
                    new GetPositionIncumbentsQuery(positionRefId, includeActing ?? false, asOfUtc),
                    cancellationToken).ConfigureAwait(false)))
            .RequirePermission(PeoplePermissions.PositionAssignments.View)
            .WithName("GetPositionIncumbents")
            .WithSummary("List workers occupying an Organization Position at a given timestamp")
            .Produces<IReadOnlyList<PositionIncumbentWorkerDto>>(StatusCodes.Status200OK);

        group.MapPost("/", async (
                [FromBody] AssignWorkerPositionCommand command,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(command, cancellationToken).ConfigureAwait(false)))
            .RequirePermission(PeoplePermissions.PositionAssignments.Assign)
            .WithName("AssignWorkerPosition")
            .WithSummary("Assign a primary, secondary, acting, or secondment seat to a worker")
            .Produces<string>(StatusCodes.Status200OK);

        group.MapPost("/transfer-primary", async (
                [FromBody] TransferWorkerPrimaryPositionCommand command,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(command, cancellationToken).ConfigureAwait(false)))
            .RequirePermission(PeoplePermissions.PositionAssignments.Assign)
            .WithName("TransferWorkerPrimaryPosition")
            .WithSummary("Atomically transfer or promote a worker to a new primary position")
            .Produces<string>(StatusCodes.Status200OK);

        group.MapPut("/{assignmentRefId}", async (
                string assignmentRefId,
                [FromBody] UpdateAssignmentBody body,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(
                    new UpdatePositionAssignmentCommand(
                        assignmentRefId, body.EffectiveFromUtc, body.EffectiveToUtc,
                        body.FtePercentage, body.WorkLocationTaxBranchRefId, body.Reason),
                    cancellationToken).ConfigureAwait(false)))
            .RequirePermission(PeoplePermissions.PositionAssignments.Update)
            .WithName("UpdatePositionAssignment")
            .WithSummary("Update FTE, work location branch, or validity dates on a position assignment")
            .Produces<string>(StatusCodes.Status200OK);

        group.MapPost("/{assignmentRefId}/end", async (
                string assignmentRefId,
                [FromBody] EndAssignmentBody body,
                ISender mediator,
                CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(
                    new EndPositionAssignmentCommand(assignmentRefId, body.EffectiveToUtc, body.Reason, ApprovedByUserId: body.ApprovedByUserId),
                    cancellationToken).ConfigureAwait(false)))
            .RequirePermission(PeoplePermissions.PositionAssignments.End)
            .WithName("EndPositionAssignment")
            .WithSummary("End an active or scheduled position assignment")
            .Produces<string>(StatusCodes.Status200OK);

        return app;
    }
}
