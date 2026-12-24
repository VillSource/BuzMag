using FluentValidation;
using Villsource.BuzMag.Organization.Contracts.v1.CostCenters.Commands;

namespace Villsource.BuzMag.Organization.Features.v1.CostCenters.Commands;

public sealed class UnblockCostCenterPostingCommandValidator : AbstractValidator<UnblockCostCenterPostingCommand>
{
    public UnblockCostCenterPostingCommandValidator() => RuleFor(x => x.RefId).ValidRefId();
}

