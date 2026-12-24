using FluentValidation;
using Villsource.BuzMag.Organization.Contracts.v1.Positions.Commands;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.Organization.Features.v1.Positions.Commands;

public sealed class ActivatePositionCommandValidator : AbstractValidator<ActivatePositionCommand>
{
    public ActivatePositionCommandValidator() =>
        RuleFor(x => x.RefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
}