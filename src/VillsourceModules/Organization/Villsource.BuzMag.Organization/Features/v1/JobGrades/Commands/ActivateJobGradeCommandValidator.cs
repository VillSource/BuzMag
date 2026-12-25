using FluentValidation;
using Villsource.BuzMag.Organization.Contracts.v1.JobGrades.Commands;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.Organization.Features.v1.JobGrades.Commands
{
    public sealed class ActivateJobGradeCommandValidator : AbstractValidator<ActivateJobGradeCommand>
    {
        public ActivateJobGradeCommandValidator() =>
            RuleFor(x => x.RefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
    }

}