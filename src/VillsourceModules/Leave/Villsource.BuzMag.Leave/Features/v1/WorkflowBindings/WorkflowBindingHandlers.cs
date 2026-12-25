using FluentValidation;
using FSH.Framework.Core.Exceptions;
using FSH.Framework.Shared.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.Leave.Contracts.v1.WorkflowBindings;
using Villsource.BuzMag.Leave.Data;
using Villsource.BuzMag.Leave.Domain;
using Villsource.BuzMag.Leave.Domain.Workflows;

namespace Villsource.BuzMag.Leave.Features.v1.WorkflowBindings;

public sealed class CreateLeaveWorkflowBindingCommandValidator : AbstractValidator<CreateLeaveWorkflowBindingCommand>
{
    public CreateLeaveWorkflowBindingCommandValidator()
    {
        RuleFor(x => x.WorkflowDefinitionId).NotEmpty().MaximumLength(LeaveRules.MaxWorkflowDefinitionIdLength);
        RuleFor(x => x.TriggerKey).NotEmpty().MaximumLength(LeaveRules.MaxTriggerKeyLength);
        RuleFor(x => x.BranchRefId).MaximumLength(LeaveRules.MaxRefIdLength);
    }
}

public sealed class CreateLeaveWorkflowBindingCommandHandler(LeaveDbContext dbContext)
    : ICommandHandler<CreateLeaveWorkflowBindingCommand, string>
{
    public async ValueTask<string> Handle(CreateLeaveWorkflowBindingCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        Guid? leaveTypeId = null;
        if (!string.IsNullOrWhiteSpace(command.LeaveTypeRefId))
        {
            string leaveTypeRefId = command.LeaveTypeRefId.Trim();
            leaveTypeId = await dbContext.LeaveTypes
                .AsNoTracking()
                .Where(x => x.ReferenceId == leaveTypeRefId)
                .Select(x => (Guid?)x.Id)
                .FirstOrDefaultAsync(cancellationToken)
                .ConfigureAwait(false);

            if (!leaveTypeId.HasValue)
            {
                throw new NotFoundException($"Leave type '{leaveTypeRefId}' was not found.");
            }
        }

        var entity = LeaveWorkflowBinding.Create(
            command.WorkflowDefinitionId,
            command.TriggerKey,
            leaveTypeId,
            command.BranchRefId,
            command.Priority);

        await dbContext.LeaveWorkflowBindings.AddAsync(entity, cancellationToken).ConfigureAwait(false);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return entity.ReferenceId;
    }
}

public sealed class UpdateLeaveWorkflowBindingCommandValidator : AbstractValidator<UpdateLeaveWorkflowBindingCommand>
{
    public UpdateLeaveWorkflowBindingCommandValidator()
    {
        RuleFor(x => x.RefId).NotEmpty();
        RuleFor(x => x.TriggerKey).NotEmpty().MaximumLength(LeaveRules.MaxTriggerKeyLength);
        RuleFor(x => x.WorkflowDefinitionId).NotEmpty().MaximumLength(LeaveRules.MaxWorkflowDefinitionIdLength);
        RuleFor(x => x.BranchRefId).MaximumLength(LeaveRules.MaxRefIdLength);
    }
}

public sealed class UpdateLeaveWorkflowBindingCommandHandler(LeaveDbContext dbContext)
    : ICommandHandler<UpdateLeaveWorkflowBindingCommand, Unit>
{
    public async ValueTask<Unit> Handle(UpdateLeaveWorkflowBindingCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        string bindingRefId = command.RefId.Trim();
        var entity = await dbContext.LeaveWorkflowBindings
            .FirstOrDefaultAsync(x => x.ReferenceId == bindingRefId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Leave workflow binding '{bindingRefId}' was not found.");

        Guid? leaveTypeId = null;
        if (!string.IsNullOrWhiteSpace(command.LeaveTypeRefId))
        {
            string leaveTypeRefId = command.LeaveTypeRefId.Trim();
            leaveTypeId = await dbContext.LeaveTypes
                .AsNoTracking()
                .Where(x => x.ReferenceId == leaveTypeRefId)
                .Select(x => (Guid?)x.Id)
                .FirstOrDefaultAsync(cancellationToken)
                .ConfigureAwait(false);

            if (!leaveTypeId.HasValue)
            {
                throw new NotFoundException($"Leave type '{leaveTypeRefId}' was not found.");
            }
        }

        entity.Update(
            command.TriggerKey,
            leaveTypeId,
            command.BranchRefId,
            command.WorkflowDefinitionId,
            command.Priority);

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Unit.Value;
    }
}

public sealed class ActivateLeaveWorkflowBindingCommandValidator : AbstractValidator<ActivateLeaveWorkflowBindingCommand>
{
    public ActivateLeaveWorkflowBindingCommandValidator() => RuleFor(x => x.RefId).NotEmpty();
}

public sealed class ActivateLeaveWorkflowBindingCommandHandler(LeaveDbContext dbContext)
    : ICommandHandler<ActivateLeaveWorkflowBindingCommand, Unit>
{
    public async ValueTask<Unit> Handle(ActivateLeaveWorkflowBindingCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        string refId = command.RefId.Trim();
        var entity = await dbContext.LeaveWorkflowBindings
            .FirstOrDefaultAsync(x => x.ReferenceId == refId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Leave workflow binding '{refId}' was not found.");

        entity.Activate();
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Unit.Value;
    }
}

public sealed class DeactivateLeaveWorkflowBindingCommandValidator : AbstractValidator<DeactivateLeaveWorkflowBindingCommand>
{
    public DeactivateLeaveWorkflowBindingCommandValidator() => RuleFor(x => x.RefId).NotEmpty();
}

public sealed class DeactivateLeaveWorkflowBindingCommandHandler(LeaveDbContext dbContext)
    : ICommandHandler<DeactivateLeaveWorkflowBindingCommand, Unit>
{
    public async ValueTask<Unit> Handle(DeactivateLeaveWorkflowBindingCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        string refId = command.RefId.Trim();
        var entity = await dbContext.LeaveWorkflowBindings
            .FirstOrDefaultAsync(x => x.ReferenceId == refId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Leave workflow binding '{refId}' was not found.");

        entity.Deactivate();
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Unit.Value;
    }
}

public sealed class DeleteLeaveWorkflowBindingCommandValidator : AbstractValidator<DeleteLeaveWorkflowBindingCommand>
{
    public DeleteLeaveWorkflowBindingCommandValidator() => RuleFor(x => x.RefId).NotEmpty();
}

public sealed class DeleteLeaveWorkflowBindingCommandHandler(LeaveDbContext dbContext)
    : ICommandHandler<DeleteLeaveWorkflowBindingCommand, Unit>
{
    public async ValueTask<Unit> Handle(DeleteLeaveWorkflowBindingCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        string refId = command.RefId.Trim();
        var entity = await dbContext.LeaveWorkflowBindings
            .FirstOrDefaultAsync(x => x.ReferenceId == refId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Leave workflow binding '{refId}' was not found.");

        entity.Delete(null);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Unit.Value;
    }
}

public sealed class GetLeaveWorkflowBindingByRefIdQueryHandler(LeaveDbContext dbContext)
    : IQueryHandler<GetLeaveWorkflowBindingByRefIdQuery, LeaveWorkflowBindingDto>
{
    public async ValueTask<LeaveWorkflowBindingDto> Handle(
        GetLeaveWorkflowBindingByRefIdQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        string refId = query.RefId.Trim();
        var entity = await dbContext.LeaveWorkflowBindings
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.ReferenceId == refId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Leave workflow binding '{refId}' was not found.");

        string? leaveTypeRefId = null;
        if (entity.LeaveTypeId.HasValue)
        {
            leaveTypeRefId = await dbContext.LeaveTypes
                .AsNoTracking()
                .Where(x => x.Id == entity.LeaveTypeId.Value)
                .Select(x => x.ReferenceId)
                .FirstOrDefaultAsync(cancellationToken)
                .ConfigureAwait(false);
        }

        return new LeaveWorkflowBindingDto(
            entity.ReferenceId,
            entity.TriggerKey,
            leaveTypeRefId,
            entity.BranchRefId,
            entity.WorkflowDefinitionId,
            entity.IsActive,
            entity.Priority);
    }
}

public sealed class SearchLeaveWorkflowBindingsQueryValidator : AbstractValidator<SearchLeaveWorkflowBindingsQuery>
{
    public SearchLeaveWorkflowBindingsQueryValidator()
    {
        RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 200);
    }
}

public sealed class SearchLeaveWorkflowBindingsQueryHandler(LeaveDbContext dbContext)
    : IQueryHandler<SearchLeaveWorkflowBindingsQuery, PagedResponse<LeaveWorkflowBindingDto>>
{
    public async ValueTask<PagedResponse<LeaveWorkflowBindingDto>> Handle(
        SearchLeaveWorkflowBindingsQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        IQueryable<LeaveWorkflowBinding> q = dbContext.LeaveWorkflowBindings.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.TriggerKey))
        {
            string trigger = query.TriggerKey.Trim();
            q = q.Where(x => x.TriggerKey == trigger);
        }

        if (!string.IsNullOrWhiteSpace(query.LeaveTypeRefId))
        {
            string leaveTypeRefId = query.LeaveTypeRefId.Trim();
            Guid? leaveTypeId = await dbContext.LeaveTypes
                .AsNoTracking()
                .Where(x => x.ReferenceId == leaveTypeRefId)
                .Select(x => (Guid?)x.Id)
                .FirstOrDefaultAsync(cancellationToken)
                .ConfigureAwait(false);

            if (!leaveTypeId.HasValue)
            {
                return EmptyPage(query.PageNumber, query.PageSize);
            }

            q = q.Where(x => x.LeaveTypeId == leaveTypeId.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.BranchRefId))
        {
            string branchRefId = query.BranchRefId.Trim();
            q = q.Where(x => x.BranchRefId == branchRefId);
        }

        if (query.IsActive.HasValue)
        {
            q = q.Where(x => x.IsActive == query.IsActive.Value);
        }

        var page = await PagedResponseHelper.CreateAsync(
            q.OrderByDescending(x => x.Priority).ThenBy(x => x.TriggerKey),
            query.PageNumber,
            query.PageSize,
            cancellationToken).ConfigureAwait(false);

        var typeIds = page.Items.Where(x => x.LeaveTypeId.HasValue).Select(x => x.LeaveTypeId!.Value).Distinct().ToList();
        var typeRefMap = typeIds.Count == 0
            ? new Dictionary<Guid, string>()
            : await dbContext.LeaveTypes
                .AsNoTracking()
                .Where(x => typeIds.Contains(x.Id))
                .ToDictionaryAsync(x => x.Id, x => x.ReferenceId, cancellationToken)
                .ConfigureAwait(false);

        return new PagedResponse<LeaveWorkflowBindingDto>
        {
            Items = page.Items.Select(x => new LeaveWorkflowBindingDto(
                x.ReferenceId,
                x.TriggerKey,
                x.LeaveTypeId.HasValue ? typeRefMap.GetValueOrDefault(x.LeaveTypeId.Value) : null,
                x.BranchRefId,
                x.WorkflowDefinitionId,
                x.IsActive,
                x.Priority)).ToList(),
            PageNumber = page.PageNumber,
            PageSize = page.PageSize,
            TotalCount = page.TotalCount,
            TotalPages = page.TotalPages
        };
    }

    private static PagedResponse<LeaveWorkflowBindingDto> EmptyPage(int pageNumber, int pageSize) => new()
    {
        Items = [],
        PageNumber = pageNumber,
        PageSize = pageSize,
        TotalCount = 0,
        TotalPages = 0
    };
}
