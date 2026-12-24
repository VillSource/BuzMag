using FluentValidation;
using Villsource.FSH.Modules.People.Domain.Persons;
using Villsource.FSH.Modules.People.Domain.PositionAssignments;
using Villsource.Tool.UniqueKey;

namespace Villsource.FSH.Modules.People.Features.v1.Common;

internal static class PeopleValidationExtensions
{
    extension<T>(IRuleBuilder<T, string> ruleBuilder)
    {
        public IRuleBuilderOptions<T, string> ValidRefId() =>
            ruleBuilder
                .NotEmpty()
                .MaximumLength(VillsourceId.KeySizes);

        public IRuleBuilderOptions<T, string> ValidWorkEmail() =>
            ruleBuilder
                .NotEmpty()
                .MaximumLength(PersonRules.MaxEmailLength)
                .Must(PersonRules.IsValidEmail)
                .WithMessage("Must be a valid email address.");

        public IRuleBuilderOptions<T, string> ValidCountryCode() =>
            ruleBuilder
                .NotEmpty()
                .Must(PersonRules.IsValidCountryCode)
                .WithMessage("Must be a 2-letter ISO country code.");
    }

    extension<T>(IRuleBuilder<T, string?> ruleBuilder)
    {
        public IRuleBuilderOptions<T, string?> ValidOptionalEmail() =>
            ruleBuilder
                .MaximumLength(PersonRules.MaxEmailLength)
                .Must(PersonRules.IsValidEmail)
                .WithMessage("Must be a valid email address.");

        public IRuleBuilderOptions<T, string?> ValidOptionalCountryCode() =>
            ruleBuilder
                .Must(PersonRules.IsValidCountryCode)
                .WithMessage("Must be a 2-letter ISO country code.");
    }

    extension<T>(IRuleBuilder<T, decimal> ruleBuilder)
    {
        public IRuleBuilderOptions<T, decimal> ValidFtePercentage() =>
            ruleBuilder
                .InclusiveBetween(PositionAssignmentRules.MinFte, PositionAssignmentRules.MaxSingleSeatFte);
    }
}
