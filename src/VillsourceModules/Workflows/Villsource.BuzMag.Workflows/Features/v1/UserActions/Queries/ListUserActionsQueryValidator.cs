using FluentValidation;
using Villsource.BuzMag.Workflows.Contracts.v1.UserActions;

namespace Villsource.BuzMag.Workflows.Features.v1.UserActions.Queries;

public sealed class ListUserActionsQueryValidator : AbstractValidator<ListUserActionsQuery>
{
    public ListUserActionsQueryValidator()
    {
        RuleFor(x => x.InstanceId)
            .NotEmpty()
            .WithMessage("InstanceId is required.")
            .MaximumLength(256);
    }
}
