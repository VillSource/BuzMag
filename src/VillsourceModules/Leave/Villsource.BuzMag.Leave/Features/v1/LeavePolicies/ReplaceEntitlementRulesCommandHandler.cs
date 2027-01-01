using FluentValidation;
using FSH.Framework.Core.Exceptions;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Villsource.BuzMag.Leave.Contracts.v1.LeavePolicies;
using Villsource.BuzMag.Leave.Data;
using Villsource.BuzMag.Leave.Domain.Identifiers;
using Villsource.BuzMag.Leave.Domain.LeavePolicies;
using Villsource.BuzMag.Leave.Domain.Specs;
using Villsource.BuzMag.Leave.Domain.ValueObjects;

namespace Villsource.BuzMag.Leave.Features.v1.LeavePolicies;

public sealed class ReplaceEntitlementRulesCommandValidator : AbstractValidator<ReplaceEntitlementRulesCommand>
{
    public ReplaceEntitlementRulesCommandValidator()
    {
        RuleFor(x => x.PolicyRefId).NotEmpty();
        RuleFor(x => x.Rules).NotNull();
        RuleForEach(x => x.Rules).ChildRules(rule =>
        {
            rule.RuleFor(r => r.MinTenureMonths).GreaterThanOrEqualTo(0);
            rule.RuleFor(r => r.MaxTenureMonths)
                .GreaterThanOrEqualTo(r => r.MinTenureMonths)
                .When(r => r.MaxTenureMonths.HasValue);
            rule.RuleFor(r => r.EntitlementUnits).GreaterThanOrEqualTo(0m);
        });
    }
}

public sealed class ReplaceEntitlementRulesCommandHandler(LeaveDbContext dbContext)
    : ICommandHandler<ReplaceEntitlementRulesCommand, Unit>
{
    public async ValueTask<Unit> Handle(ReplaceEntitlementRulesCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        string rawRefId = command.PolicyRefId?.Trim() ?? string.Empty;
        if (!LeavePolicyRefId.TryFrom(rawRefId, out LeavePolicyRefId policyRefId))
        {
            throw new NotFoundException($"Leave policy '{rawRefId}' was not found.");
        }

        LeavePolicy entity = await dbContext.LeavePolicies
            .Include(x => x.EntitlementRules)
            .FirstOrDefaultAsync(x => x.ReferenceId == policyRefId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException($"Leave policy '{policyRefId.Value}' was not found.");

        entity.ReplaceEntitlementRules(
            command.Rules.Select(r => new EntitlementRuleSpec(
                TenureRange.Create(r.MinTenureMonths, r.MaxTenureMonths),
                LeaveUnits.From(r.EntitlementUnits))));

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Unit.Value;
    }
}
