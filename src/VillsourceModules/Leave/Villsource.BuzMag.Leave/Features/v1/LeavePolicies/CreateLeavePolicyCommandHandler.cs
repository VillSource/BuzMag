using System.Net;
using FluentValidation;
using FSH.Framework.Core.Exceptions;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.Leave.Contracts.Constants;
using Villsource.BuzMag.Leave.Contracts.v1.LeavePolicies;
using Villsource.BuzMag.Leave.Data;
using Villsource.BuzMag.Leave.Domain;
using Villsource.BuzMag.Leave.Domain.Identifiers;
using Villsource.BuzMag.Leave.Domain.LeavePolicies;
using Villsource.BuzMag.Leave.Domain.Specs;
using Villsource.BuzMag.Leave.Domain.ValueObjects;
using Villsource.BuzMag.Leave.Features.v1.Shared;

namespace Villsource.BuzMag.Leave.Features.v1.LeavePolicies;

public sealed class CreateLeavePolicyCommandValidator : AbstractValidator<CreateLeavePolicyCommand>
{
    public CreateLeavePolicyCommandValidator()
    {
        RuleFor(x => x.LeaveTypeRefId).NotEmpty();
        RuleFor(x => x.Code).NotEmpty().MaximumLength(LeaveRules.MaxCodeLength);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(LeaveRules.MaxNameLength);
        RuleFor(x => x.AccrualType)
            .Must(AccrualType.IsValidKey)
            .WithMessage($"AccrualType must be one of: {AccrualType.AllowedKeysDescription}.");
        RuleFor(x => x.MaxCarryOverDays).GreaterThanOrEqualTo(0m);
        RuleFor(x => x.CarryOverExpiryMonths).GreaterThan(0).When(x => x.CarryOverExpiryMonths.HasValue);
    }
}

public sealed class CreateLeavePolicyCommandHandler(LeaveDbContext dbContext)
    : ICommandHandler<CreateLeavePolicyCommand, string>
{
    public async ValueTask<string> Handle(CreateLeavePolicyCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        LeaveCode code = LeaveCode.From(command.Code);
        bool exists = await dbContext.LeavePolicies
            .AnyAsync(x => x.Code == code, cancellationToken)
            .ConfigureAwait(false);

        if (exists)
        {
            throw new CustomException($"Leave policy with code '{code.Value}' already exists.", [], HttpStatusCode.Conflict);
        }

        LeaveTypeId leaveTypeId = await LeaveReferenceLookup
            .FindLeaveTypeIdAsync(dbContext, command.LeaveTypeRefId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Leave type '{command.LeaveTypeRefId}' was not found.");

        LeavePolicy entity = LeavePolicy.Create(new CreateLeavePolicySpec(
            leaveTypeId,
            code,
            command.Name,
            AccrualType.FromKey(command.AccrualType),
            CarryOverPolicy.Create(command.MaxCarryOverDays, command.CarryOverExpiryMonths),
            command.BlockOnUnscheduledDay));

        if (command.EntitlementRules is { Count: > 0 })
        {
            entity.ReplaceEntitlementRules(
                command.EntitlementRules.Select(r => new EntitlementRuleSpec(
                    TenureRange.Create(r.MinTenureMonths, r.MaxTenureMonths),
                    LeaveUnits.From(r.EntitlementUnits))));
        }

        await dbContext.LeavePolicies.AddAsync(entity, cancellationToken).ConfigureAwait(false);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return entity.ReferenceId.Value;
    }
}
