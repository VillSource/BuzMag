using FluentValidation;
using FSH.Framework.Core.Exceptions;
using Mediator;
using Villsource.BuzMag.Leave.Contracts.v1.WorkflowBindings;
using Villsource.BuzMag.Leave.Data;
using Villsource.BuzMag.Leave.Domain;
using Villsource.BuzMag.Leave.Domain.Identifiers;
using Villsource.BuzMag.Leave.Domain.ValueObjects;
using Villsource.BuzMag.Leave.Domain.Workflows;
using Villsource.BuzMag.Leave.Features.v1.Shared;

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
    public async ValueTask<string> Handle(
        CreateLeaveWorkflowBindingCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        LeaveTypeId? leaveTypeId = null;
        if (!string.IsNullOrWhiteSpace(command.LeaveTypeRefId))
        {
            leaveTypeId = await LeaveReferenceLookup
                .FindLeaveTypeIdAsync(dbContext, command.LeaveTypeRefId, cancellationToken)
                .ConfigureAwait(false)
                ?? throw new NotFoundException($"Leave type '{command.LeaveTypeRefId.Trim()}' was not found.");
        }

        WorkflowDefinitionKey workflowDefinitionId = WorkflowDefinitionKey.From(command.WorkflowDefinitionId);
        WorkflowTriggerKey? triggerKey = string.IsNullOrWhiteSpace(command.TriggerKey)
            ? null
            : WorkflowTriggerKey.From(command.TriggerKey);
        BranchRefId? branchRefId = string.IsNullOrWhiteSpace(command.BranchRefId)
            ? null
            : BranchRefId.From(command.BranchRefId);

        LeaveWorkflowBinding entity = LeaveWorkflowBinding.Create(
            workflowDefinitionId,
            triggerKey,
            leaveTypeId,
            branchRefId,
            command.Priority);

        await dbContext.LeaveWorkflowBindings.AddAsync(entity, cancellationToken).ConfigureAwait(false);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return entity.ReferenceId.Value;
    }
}
