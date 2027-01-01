using FluentValidation;
using FSH.Framework.Core.Exceptions;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.Leave.Contracts.v1.WorkflowBindings;
using Villsource.BuzMag.Leave.Data;
using Villsource.BuzMag.Leave.Domain;
using Villsource.BuzMag.Leave.Domain.Identifiers;
using Villsource.BuzMag.Leave.Domain.ValueObjects;
using Villsource.BuzMag.Leave.Domain.Workflows;
using Villsource.BuzMag.Leave.Features.v1.Shared;

namespace Villsource.BuzMag.Leave.Features.v1.WorkflowBindings;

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
    public async ValueTask<Unit> Handle(
        UpdateLeaveWorkflowBindingCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        string trimmedRefId = command.RefId?.Trim() ?? string.Empty;
        if (!LeaveWorkflowBindingRefId.TryFrom(trimmedRefId, out LeaveWorkflowBindingRefId bindingRefId))
        {
            throw new NotFoundException($"Leave workflow binding '{trimmedRefId}' was not found.");
        }

        LeaveWorkflowBinding entity = await dbContext.LeaveWorkflowBindings
            .FirstOrDefaultAsync(x => x.ReferenceId == bindingRefId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Leave workflow binding '{bindingRefId.Value}' was not found.");

        LeaveTypeId? leaveTypeId = null;
        if (!string.IsNullOrWhiteSpace(command.LeaveTypeRefId))
        {
            leaveTypeId = await LeaveReferenceLookup
                .FindLeaveTypeIdAsync(dbContext, command.LeaveTypeRefId, cancellationToken)
                .ConfigureAwait(false)
                ?? throw new NotFoundException($"Leave type '{command.LeaveTypeRefId.Trim()}' was not found.");
        }

        BranchRefId? branchRefId = string.IsNullOrWhiteSpace(command.BranchRefId)
            ? null
            : BranchRefId.From(command.BranchRefId);

        entity.Update(
            WorkflowTriggerKey.From(command.TriggerKey),
            leaveTypeId,
            branchRefId,
            WorkflowDefinitionKey.From(command.WorkflowDefinitionId),
            command.Priority);

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Unit.Value;
    }
}
