using FluentValidation;
using Villsource.BuzMag.Workflows.Contracts.v1.UserActions;

namespace Villsource.BuzMag.Workflows.Features.v1.UserActions;

public sealed class TriggerUserActionCommandValidator : AbstractValidator<TriggerUserActionCommand>
{
    public TriggerUserActionCommandValidator()
    {
        RuleFor(x => x.InstanceId)
            .NotEmpty()
            .WithMessage("InstanceId is required.")
            .MaximumLength(256);

        RuleFor(x => x.CorrelationId)
            .NotEmpty()
            .WithMessage("CorrelationId is required.")
            .MaximumLength(256);

        RuleFor(x => x.ActivityId)
            .MaximumLength(256)
            .Must(id => id is null || !string.IsNullOrWhiteSpace(id))
            .WithMessage("ActivityId must not be whitespace when provided.");

        RuleFor(x => x.CustomActionName)
            .NotEmpty()
            .WithMessage("CustomActionName is required when Action is Custom.")
            .MaximumLength(128)
            .When(x => x.Action == UserActionType.Custom);
    }
}
