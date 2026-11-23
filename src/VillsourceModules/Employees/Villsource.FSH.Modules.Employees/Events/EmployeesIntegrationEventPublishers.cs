using FSH.Framework.Eventing.Abstractions;
using Mediator;
using Microsoft.Extensions.Logging;
using Villsource.FSH.Modules.Employees.Contracts.Events;
using Villsource.FSH.Modules.Employees.Domain.Contracts.Events;
using Villsource.FSH.Modules.Employees.Domain.Employees.Events;
using Villsource.FSH.Modules.Employees.Domain.Employments.Events;

namespace Villsource.FSH.Modules.Employees.Events;

public sealed partial class EmployeesIntegrationEventPublishers(
    IEventBus eventBus,
    ILogger<EmployeesIntegrationEventPublishers> logger) :
    INotificationHandler<EmployeeCreatedDomainEvent>,
    INotificationHandler<EmployeeUserBoundDomainEvent>,
    INotificationHandler<EmployeeUserUnboundDomainEvent>,
    INotificationHandler<EmploymentAssignedDomainEvent>,
    INotificationHandler<EmploymentEndedDomainEvent>,
    INotificationHandler<ContractCreatedDomainEvent>,
    INotificationHandler<ContractActivatedDomainEvent>,
    INotificationHandler<ContractTerminatedDomainEvent>,
    INotificationHandler<EmployeeTerminatedDomainEvent>
{
    public async ValueTask Handle(EmployeeCreatedDomainEvent notification, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(notification);
        LogPublishingEmployeeCreated(notification.EmployeeRefId);

        await eventBus.PublishAsync(
            new EmployeeCreatedIntegrationEvent(
                Id: notification.EventId,
                OccurredOnUtc: notification.OccurredOnUtc.UtcDateTime,
                TenantId: notification.TenantId,
                CorrelationId: notification.EventId.ToString(),
                Source: nameof(EmployeesIntegrationEventPublishers),
                EmployeeId: notification.EmployeeId,
                EmployeeRefId: notification.EmployeeRefId,
                LegalEntityRefId: notification.LegalEntityRefId,
                EmployeeCode: notification.EmployeeCode,
                WorkEmail: notification.WorkEmail,
                UserId: notification.UserId),
            cancellationToken).ConfigureAwait(false);
    }

    public async ValueTask Handle(EmployeeUserBoundDomainEvent notification, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(notification);
        LogPublishingEmployeeUserBound(notification.EmployeeRefId, notification.UserId);

        await eventBus.PublishAsync(
            new EmployeeUserBoundIntegrationEvent(
                Id: notification.EventId,
                OccurredOnUtc: notification.OccurredOnUtc.UtcDateTime,
                TenantId: notification.TenantId,
                CorrelationId: notification.EventId.ToString(),
                Source: nameof(EmployeesIntegrationEventPublishers),
                EmployeeId: notification.EmployeeId,
                EmployeeRefId: notification.EmployeeRefId,
                UserId: notification.UserId),
            cancellationToken).ConfigureAwait(false);
    }

    public async ValueTask Handle(EmployeeUserUnboundDomainEvent notification, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(notification);
        LogPublishingEmployeeUserUnbound(notification.EmployeeRefId, notification.PreviousUserId);

        await eventBus.PublishAsync(
            new EmployeeUserUnboundIntegrationEvent(
                Id: notification.EventId,
                OccurredOnUtc: notification.OccurredOnUtc.UtcDateTime,
                TenantId: notification.TenantId,
                CorrelationId: notification.EventId.ToString(),
                Source: nameof(EmployeesIntegrationEventPublishers),
                EmployeeId: notification.EmployeeId,
                EmployeeRefId: notification.EmployeeRefId,
                PreviousUserId: notification.PreviousUserId),
            cancellationToken).ConfigureAwait(false);
    }

    public async ValueTask Handle(EmploymentAssignedDomainEvent notification, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(notification);
        LogPublishingEmploymentAssigned(notification.EmployeeRefId, notification.PositionRefId);

        await eventBus.PublishAsync(
            new EmploymentAssignedIntegrationEvent(
                Id: notification.EventId,
                OccurredOnUtc: notification.OccurredOnUtc.UtcDateTime,
                TenantId: notification.TenantId,
                CorrelationId: notification.EventId.ToString(),
                Source: nameof(EmployeesIntegrationEventPublishers),
                EmploymentId: notification.EmploymentId,
                EmploymentRefId: notification.EmploymentRefId,
                EmployeeId: notification.EmployeeId,
                EmployeeRefId: notification.EmployeeRefId,
                PositionRefId: notification.PositionRefId,
                AssignmentType: notification.AssignmentType,
                IsPrimary: notification.IsPrimary,
                EffectiveFrom: notification.EffectiveFrom,
                EffectiveTo: notification.EffectiveTo),
            cancellationToken).ConfigureAwait(false);
    }

    public async ValueTask Handle(EmploymentEndedDomainEvent notification, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(notification);
        LogPublishingEmploymentEnded(notification.EmploymentRefId, notification.PositionRefId);

        await eventBus.PublishAsync(
            new EmploymentEndedIntegrationEvent(
                Id: notification.EventId,
                OccurredOnUtc: notification.OccurredOnUtc.UtcDateTime,
                TenantId: notification.TenantId,
                CorrelationId: notification.EventId.ToString(),
                Source: nameof(EmployeesIntegrationEventPublishers),
                EmploymentId: notification.EmploymentId,
                EmploymentRefId: notification.EmploymentRefId,
                EmployeeId: notification.EmployeeId,
                EmployeeRefId: notification.EmployeeRefId,
                PositionRefId: notification.PositionRefId,
                EffectiveTo: notification.EffectiveTo),
            cancellationToken).ConfigureAwait(false);
    }

    public async ValueTask Handle(ContractCreatedDomainEvent notification, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(notification);
        LogPublishingContractCreated(notification.ContractRefId, notification.EmployeeRefId);

        await eventBus.PublishAsync(
            new ContractCreatedIntegrationEvent(
                Id: notification.EventId,
                OccurredOnUtc: notification.OccurredOnUtc.UtcDateTime,
                TenantId: notification.TenantId,
                CorrelationId: notification.EventId.ToString(),
                Source: nameof(EmployeesIntegrationEventPublishers),
                ContractId: notification.ContractId,
                ContractRefId: notification.ContractRefId,
                EmployeeId: notification.EmployeeId,
                EmployeeRefId: notification.EmployeeRefId,
                EmploymentId: notification.EmploymentId,
                ContractNumber: notification.ContractNumber,
                ContractType: notification.ContractType,
                Status: notification.Status),
            cancellationToken).ConfigureAwait(false);
    }

    public async ValueTask Handle(ContractActivatedDomainEvent notification, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(notification);
        LogPublishingContractActivated(notification.ContractRefId);

        await eventBus.PublishAsync(
            new ContractActivatedIntegrationEvent(
                Id: notification.EventId,
                OccurredOnUtc: notification.OccurredOnUtc.UtcDateTime,
                TenantId: notification.TenantId,
                CorrelationId: notification.EventId.ToString(),
                Source: nameof(EmployeesIntegrationEventPublishers),
                ContractId: notification.ContractId,
                ContractRefId: notification.ContractRefId,
                EmployeeId: notification.EmployeeId,
                EmploymentId: notification.EmploymentId,
                ContractNumber: notification.ContractNumber),
            cancellationToken).ConfigureAwait(false);
    }

    public async ValueTask Handle(ContractTerminatedDomainEvent notification, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(notification);
        LogPublishingContractTerminated(notification.ContractRefId);

        await eventBus.PublishAsync(
            new ContractTerminatedIntegrationEvent(
                Id: notification.EventId,
                OccurredOnUtc: notification.OccurredOnUtc.UtcDateTime,
                TenantId: notification.TenantId,
                CorrelationId: notification.EventId.ToString(),
                Source: nameof(EmployeesIntegrationEventPublishers),
                ContractId: notification.ContractId,
                ContractRefId: notification.ContractRefId,
                EmployeeId: notification.EmployeeId,
                EmploymentId: notification.EmploymentId,
                ContractNumber: notification.ContractNumber,
                TerminationDate: notification.TerminationDate,
                Reason: notification.Reason),
            cancellationToken).ConfigureAwait(false);
    }

    public async ValueTask Handle(EmployeeTerminatedDomainEvent notification, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(notification);
        LogPublishingEmployeeTerminated(notification.EmployeeRefId);

        await eventBus.PublishAsync(
            new EmployeeTerminatedIntegrationEvent(
                Id: notification.EventId,
                OccurredOnUtc: notification.OccurredOnUtc.UtcDateTime,
                TenantId: notification.TenantId,
                CorrelationId: notification.EventId.ToString(),
                Source: nameof(EmployeesIntegrationEventPublishers),
                EmployeeId: notification.EmployeeId,
                EmployeeRefId: notification.EmployeeRefId,
                UserId: notification.UserId,
                TerminationDate: notification.TerminationDate,
                Reason: notification.Reason),
            cancellationToken).ConfigureAwait(false);
    }

    [LoggerMessage(LogLevel.Information, "Publishing EmployeeCreatedIntegrationEvent for Employee {EmployeeRefId}")]
    partial void LogPublishingEmployeeCreated(string employeeRefId);

    [LoggerMessage(LogLevel.Information, "Publishing EmployeeUserBoundIntegrationEvent for Employee {EmployeeRefId} and User {UserId}")]
    partial void LogPublishingEmployeeUserBound(string employeeRefId, string userId);

    [LoggerMessage(LogLevel.Information, "Publishing EmployeeUserUnboundIntegrationEvent for Employee {EmployeeRefId} (PreviousUser {PreviousUserId})")]
    partial void LogPublishingEmployeeUserUnbound(string employeeRefId, string previousUserId);

    [LoggerMessage(LogLevel.Information, "Publishing EmploymentAssignedIntegrationEvent for Employee {EmployeeRefId} and Position {PositionRefId}")]
    partial void LogPublishingEmploymentAssigned(string employeeRefId, string positionRefId);

    [LoggerMessage(LogLevel.Information, "Publishing EmploymentEndedIntegrationEvent for Employment {EmploymentRefId} and Position {PositionRefId}")]
    partial void LogPublishingEmploymentEnded(string employmentRefId, string positionRefId);

    [LoggerMessage(LogLevel.Information, "Publishing ContractCreatedIntegrationEvent for Contract {ContractRefId} (Employee {EmployeeRefId})")]
    partial void LogPublishingContractCreated(string contractRefId, string employeeRefId);

    [LoggerMessage(LogLevel.Information, "Publishing ContractActivatedIntegrationEvent for Contract {ContractRefId}")]
    partial void LogPublishingContractActivated(string contractRefId);

    [LoggerMessage(LogLevel.Information, "Publishing ContractTerminatedIntegrationEvent for Contract {ContractRefId}")]
    partial void LogPublishingContractTerminated(string contractRefId);

    [LoggerMessage(LogLevel.Information, "Publishing EmployeeTerminatedIntegrationEvent for Employee {EmployeeRefId}")]
    partial void LogPublishingEmployeeTerminated(string employeeRefId);
}
