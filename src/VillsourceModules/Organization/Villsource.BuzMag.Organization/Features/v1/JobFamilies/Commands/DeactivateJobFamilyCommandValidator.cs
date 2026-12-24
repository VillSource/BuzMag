using FluentValidation;
using Villsource.BuzMag.Organization.Contracts.v1.JobFamilies.Commands;

namespace Villsource.BuzMag.Organization.Features.v1.JobFamilies.Commands;

public sealed class DeactivateJobFamilyCommandValidator : AbstractValidator<DeactivateJobFamilyCommand>
{
    public DeactivateJobFamilyCommandValidator()
    {
        RuleFor(x => x.RefId).NotEmpty();
    }
}
