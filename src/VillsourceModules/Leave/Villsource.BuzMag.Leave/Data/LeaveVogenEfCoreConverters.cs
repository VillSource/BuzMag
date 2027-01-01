using Villsource.BuzMag.Leave.Domain.Identifiers;
using Villsource.BuzMag.Leave.Domain.ValueObjects;
using Vogen;

namespace Villsource.BuzMag.Leave.Data;

[EfCoreConverter<LeaveTypeId>]
[EfCoreConverter<LeavePolicyId>]
[EfCoreConverter<LeaveEntitlementRuleId>]
[EfCoreConverter<LeaveBalanceId>]
[EfCoreConverter<LeaveLedgerEntryId>]
[EfCoreConverter<LeaveRequestId>]
[EfCoreConverter<LeaveRequestDayId>]
[EfCoreConverter<LeaveWorkflowBindingId>]
[EfCoreConverter<LeaveWorkflowExecutionId>]
[EfCoreConverter<LeaveTypeRefId>]
[EfCoreConverter<LeavePolicyRefId>]
[EfCoreConverter<LeaveBalanceRefId>]
[EfCoreConverter<LeaveLedgerEntryRefId>]
[EfCoreConverter<LeaveRequestRefId>]
[EfCoreConverter<LeaveWorkflowBindingRefId>]
[EfCoreConverter<LeaveWorkflowExecutionRefId>]
[EfCoreConverter<EmployeeRefId>]
[EfCoreConverter<BranchRefId>]
[EfCoreConverter<ShiftDefinitionRefId>]
[EfCoreConverter<LeaveCode>]
[EfCoreConverter<LeaveRequestNo>]
[EfCoreConverter<PolicyYear>]
[EfCoreConverter<LeaveUnits>]
[EfCoreConverter<SignedLeaveUnits>]
[EfCoreConverter<RequestedHours>]
[EfCoreConverter<TenureMonths>]
[EfCoreConverter<WorkflowTriggerKey>]
[EfCoreConverter<WorkflowDefinitionKey>]
[EfCoreConverter<WorkflowInstanceKey>]
internal static partial class LeaveVogenEfCoreConverters;
