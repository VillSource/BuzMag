using FSH.Framework.Shared.Persistence;
using Mediator;

namespace Villsource.BuzMag.Leave.Contracts.v1.LeavePolicies;

public sealed record LeaveEntitlementRuleDto(
    int MinTenureMonths,
    int? MaxTenureMonths,
    decimal EntitlementUnits);

public sealed record LeaveEntitlementRuleInput(
    int MinTenureMonths,
    int? MaxTenureMonths,
    decimal EntitlementUnits);

public sealed record LeavePolicyDto(
    string RefId,
    string LeaveTypeRefId,
    string Code,
    string Name,
    string AccrualType,
    decimal MaxCarryOverDays,
    int? CarryOverExpiryMonths,
    bool BlockOnUnscheduledDay,
    bool IsActive,
    IReadOnlyList<LeaveEntitlementRuleDto> EntitlementRules);

public sealed record CreateLeavePolicyCommand(
    string LeaveTypeRefId,
    string Code,
    string Name,
    string AccrualType,
    decimal MaxCarryOverDays = 0m,
    int? CarryOverExpiryMonths = null,
    bool BlockOnUnscheduledDay = true,
    IReadOnlyList<LeaveEntitlementRuleInput>? EntitlementRules = null) : ICommand<string>;

public sealed record UpdateLeavePolicyRequest(
    string Name,
    string AccrualType,
    decimal MaxCarryOverDays,
    int? CarryOverExpiryMonths,
    bool BlockOnUnscheduledDay);

public sealed record UpdateLeavePolicyCommand(
    string RefId,
    string Name,
    string AccrualType,
    decimal MaxCarryOverDays,
    int? CarryOverExpiryMonths,
    bool BlockOnUnscheduledDay) : ICommand;

public sealed record ReplaceEntitlementRulesRequest(
    IReadOnlyList<LeaveEntitlementRuleInput> Rules);

public sealed record ReplaceEntitlementRulesCommand(
    string PolicyRefId,
    IReadOnlyList<LeaveEntitlementRuleInput> Rules) : ICommand;

public sealed record ActivateLeavePolicyCommand(string RefId) : ICommand;

public sealed record DeactivateLeavePolicyCommand(string RefId) : ICommand;

public sealed record DeleteLeavePolicyCommand(string RefId) : ICommand;

public sealed record GetLeavePolicyByRefIdQuery(string RefId) : IQuery<LeavePolicyDto>;

public sealed record SearchLeavePoliciesQuery(
    string? LeaveTypeRefId = null,
    string? Keyword = null,
    bool? IsActive = null,
    int PageNumber = 1,
    int PageSize = 20) : IQuery<PagedResponse<LeavePolicyDto>>;
