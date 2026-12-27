using FluentValidation;
using Villsource.BuzMag.Workflows.Constants;
using Villsource.BuzMag.Workflows.Contracts.v1.UserActions;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.Workflows.Features.v1.UserActions.Commands;

public sealed class TriggerUserActionCommandValidator : AbstractValidator<TriggerUserActionCommand>
{
    public TriggerUserActionCommandValidator()
    {
        RuleFor(x => x.InstanceId)
            .NotEmpty()
            .WithMessage("InstanceId is required.")
            .MaximumLength(256);

        RuleFor(x => x.AssignmentRefId)
            .IsVillsourceId()
            .WithMessage("AssignmentRefId must be a valid workflow reference.")
            .When(x => x.AssignmentRefId is not null);

        RuleFor(x => x.Action)
            .NotEmpty()
            .WithMessage("Action is required.")
            .MaximumLength(128)
            .Must(action => !string.IsNullOrWhiteSpace(action) &&
                            !string.IsNullOrWhiteSpace(WorkflowActivityConstants.StripEventPrefix(action)))
            .WithMessage("Action must contain a valid action name.");
    }
}
