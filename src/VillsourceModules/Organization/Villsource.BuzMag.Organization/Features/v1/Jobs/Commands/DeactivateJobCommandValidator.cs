using FluentValidation;
using Villsource.BuzMag.Organization.Contracts.v1.Jobs.Commands;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.Organization.Features.v1.Jobs;

public sealed class DeactivateJobCommandValidator : AbstractValidator<DeactivateJobCommand>
{
    public DeactivateJobCommandValidator() =>
        RuleFor(x => x.RefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
}