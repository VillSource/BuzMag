using FluentValidation;
using Villsource.FSH.Modules.Employees.Contracts.Constants;
using Villsource.FSH.Modules.Employees.Contracts.v1.Employees.Commands;
using Villsource.FSH.Modules.Employees.Domain.Employees;
using Villsource.Tool.UniqueKey;

namespace Villsource.FSH.Modules.Employees.Features.v1.Employees.Commands;

public sealed class CreateEmployeeCommandValidator : AbstractValidator<CreateEmployeeCommand>
{
    public CreateEmployeeCommandValidator()
    {
        RuleFor(x => x.LegalEntityRefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
        RuleFor(x => x.EmployeeCode)
            .NotEmpty()
            .MaximumLength(EmployeeRules.MaxEmployeeCodeLength)
            .Must(EmployeeRules.IsValidEmployeeCode)
            .WithMessage($"EmployeeCode must be 2-{EmployeeRules.MaxEmployeeCodeLength} uppercase alphanumeric characters, hyphens, or underscores.");

        RuleFor(x => x.Title).NotEmpty().MaximumLength(EmployeeRules.MaxTitleLength);
        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(EmployeeRules.MaxNameLength);
        RuleFor(x => x.MiddleName).MaximumLength(EmployeeRules.MaxNameLength)
            .When(x => !string.IsNullOrWhiteSpace(x.MiddleName));
        RuleFor(x => x.LastName).NotEmpty().MaximumLength(EmployeeRules.MaxNameLength);

        RuleFor(x => x.InternationalTitle).NotEmpty().MaximumLength(EmployeeRules.MaxTitleLength);
        RuleFor(x => x.InternationalFirstName).NotEmpty().MaximumLength(EmployeeRules.MaxNameLength);
        RuleFor(x => x.InternationalMiddleName).MaximumLength(EmployeeRules.MaxNameLength)
            .When(x => !string.IsNullOrWhiteSpace(x.InternationalMiddleName));
        RuleFor(x => x.InternationalLastName).NotEmpty().MaximumLength(EmployeeRules.MaxNameLength);

        RuleFor(x => x.Nickname).MaximumLength(EmployeeRules.MaxNicknameLength)
            .When(x => !string.IsNullOrWhiteSpace(x.Nickname));
        RuleFor(x => x.UserId).MaximumLength(EmployeeRules.MaxUserIdLength)
            .When(x => !string.IsNullOrWhiteSpace(x.UserId));

        RuleFor(x => x.WorkEmail).NotEmpty().EmailAddress().MaximumLength(EmployeeRules.MaxEmailLength);
        RuleFor(x => x.PersonalEmail).EmailAddress().MaximumLength(EmployeeRules.MaxEmailLength)
            .When(x => !string.IsNullOrWhiteSpace(x.PersonalEmail));
        RuleFor(x => x.WorkPhone).MaximumLength(EmployeeRules.MaxPhoneLength)
            .When(x => !string.IsNullOrWhiteSpace(x.WorkPhone));
        RuleFor(x => x.MobilePhone).MaximumLength(EmployeeRules.MaxPhoneLength)
            .When(x => !string.IsNullOrWhiteSpace(x.MobilePhone));
        RuleFor(x => x.AvatarUrl).MaximumLength(EmployeeRules.MaxAvatarUrlLength)
            .When(x => !string.IsNullOrWhiteSpace(x.AvatarUrl));

        RuleFor(x => x.EmploymentType)
            .NotEmpty()
            .Must(EmploymentType.IsValidKey)
            .WithMessage($"EmploymentType must be one of: {EmploymentType.AllowedKeysDescription}.");

        RuleFor(x => x.Status)
            .NotEmpty()
            .Must(EmployeeStatus.IsValidKey)
            .Must(s => !string.Equals(s?.Trim(), EmployeeStatus.Terminated.Key, StringComparison.OrdinalIgnoreCase))
            .WithMessage($"Status must be one of: {EmployeeStatus.AllowedKeysDescription} (excluding {EmployeeStatus.Terminated.Key}).");

        RuleFor(x => x.Gender)
            .Must(Gender.IsValidKey)
            .WithMessage($"Gender must be one of: {Gender.AllowedKeysDescription}.")
            .When(x => !string.IsNullOrWhiteSpace(x.Gender));

        RuleFor(x => x.Nationality).MaximumLength(EmployeeRules.MaxNationalityLength)
            .When(x => !string.IsNullOrWhiteSpace(x.Nationality));
        RuleFor(x => x.NationalId).MaximumLength(EmployeeRules.MaxIdentityNumberLength)
            .When(x => !string.IsNullOrWhiteSpace(x.NationalId));
        RuleFor(x => x.PassportNumber).MaximumLength(EmployeeRules.MaxIdentityNumberLength)
            .When(x => !string.IsNullOrWhiteSpace(x.PassportNumber));
        RuleFor(x => x.EmergencyContactName).MaximumLength(EmployeeRules.MaxEmergencyContactNameLength)
            .When(x => !string.IsNullOrWhiteSpace(x.EmergencyContactName));
        RuleFor(x => x.EmergencyContactRelationship).MaximumLength(EmployeeRules.MaxEmergencyContactRelationshipLength)
            .When(x => !string.IsNullOrWhiteSpace(x.EmergencyContactRelationship));
        RuleFor(x => x.EmergencyContactPhone).MaximumLength(EmployeeRules.MaxPhoneLength)
            .When(x => !string.IsNullOrWhiteSpace(x.EmergencyContactPhone));

        RuleFor(x => x.ProbationEndDate)
            .GreaterThanOrEqualTo(x => x.HireDate)
            .When(x => x.ProbationEndDate.HasValue);
    }
}
