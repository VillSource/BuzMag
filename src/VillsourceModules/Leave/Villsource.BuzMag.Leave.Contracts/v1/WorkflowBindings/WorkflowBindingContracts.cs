using FSH.Framework.Shared.Persistence;
using Mediator;

namespace Villsource.BuzMag.Leave.Contracts.v1.WorkflowBindings;

public sealed record LeaveWorkflowBindingDto(
    string RefId,
    string TriggerKey,
    string? LeaveTypeRefId,
    string? BranchRefId,
    string WorkflowDefinitionId,
    bool IsActive,
    int Priority);

public sealed record CreateLeaveWorkflowBindingCommand(
    string WorkflowDefinitionId,
    string TriggerKey = "Leave.RequestSubmitted",
    string? LeaveTypeRefId = null,
    string? BranchRefId = null,
    int Priority = 0) : ICommand<string>;

public sealed record UpdateLeaveWorkflowBindingRequest(
    string TriggerKey,
    string? LeaveTypeRefId,
    string? BranchRefId,
    string WorkflowDefinitionId,
    int Priority);

public sealed record UpdateLeaveWorkflowBindingCommand(
    string RefId,
    string TriggerKey,
    string? LeaveTypeRefId,
    string? BranchRefId,
    string WorkflowDefinitionId,
    int Priority) : ICommand;

public sealed record ActivateLeaveWorkflowBindingCommand(string RefId) : ICommand;

public sealed record DeactivateLeaveWorkflowBindingCommand(string RefId) : ICommand;

public sealed record DeleteLeaveWorkflowBindingCommand(string RefId) : ICommand;

public sealed record GetLeaveWorkflowBindingByRefIdQuery(string RefId) : IQuery<LeaveWorkflowBindingDto>;

public sealed record SearchLeaveWorkflowBindingsQuery(
    string? TriggerKey = null,
    string? LeaveTypeRefId = null,
    string? BranchRefId = null,
    bool? IsActive = null,
    int PageNumber = 1,
    int PageSize = 20) : IQuery<PagedResponse<LeaveWorkflowBindingDto>>;
