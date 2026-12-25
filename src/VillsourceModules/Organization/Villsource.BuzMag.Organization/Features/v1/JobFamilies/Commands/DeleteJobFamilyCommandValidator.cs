using FluentValidation;
using Villsource.BuzMag.Organization.Contracts.v1.JobFamilies.Commands;

namespace Villsource.BuzMag.Organization.Features.v1.JobFamilies.Commands;

public sealed class DeleteJobFamilyCommandValidator : AbstractValidator<DeleteJobFamilyCommand>
{
    public DeleteJobFamilyCommandValidator()
    {
        RuleFor(x => x.RefId).NotEmpty();
    }
}
