using FluentValidation;
using Villsource.BuzMag.Organization.Contracts.v1.JobGrades.Commands;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.Organization.Features.v1.JobGrades.Commands
{
    public sealed class DeleteJobGradeCommandValidator : AbstractValidator<DeleteJobGradeCommand>
    {
        public DeleteJobGradeCommandValidator() =>
            RuleFor(x => x.RefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
    }

}