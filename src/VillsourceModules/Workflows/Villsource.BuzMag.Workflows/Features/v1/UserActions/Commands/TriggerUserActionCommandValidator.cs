using FluentValidation;
using Villsource.BuzMag.Workflows.Constants;
using Villsource.BuzMag.Workflows.Contracts.v1.UserActions;

namespace Villsource.BuzMag.Workflows.Features.v1.UserActions.Commands;

public sealed class TriggerUserActionCommandValidator : AbstractValidator<TriggerUserActionCommand>
{
    public TriggerUserActionCommandValidator()
    {
        RuleFor(x => x.InstanceId)
            .NotEmpty()
            .WithMessage("InstanceId is required.")
            .MaximumLength(256);

        RuleFor(x => x.Action)
            .NotEmpty()
            .WithMessage("Action is required.")
            .MaximumLength(128)
            .Must(action => !string.IsNullOrWhiteSpace(action) &&
                            !string.IsNullOrWhiteSpace(WorkflowActivityConstants.StripEventPrefix(action)))
            .WithMessage("Action must contain a valid action name.");
    }
}
