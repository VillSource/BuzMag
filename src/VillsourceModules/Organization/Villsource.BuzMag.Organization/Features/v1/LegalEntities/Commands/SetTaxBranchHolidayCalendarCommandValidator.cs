using FluentValidation;
using Villsource.BuzMag.Organization.Contracts.v1.LegalEntities.Commands;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.Organization.Features.v1.LegalEntities;

public sealed class SetTaxBranchHolidayCalendarCommandValidator
    : AbstractValidator<SetTaxBranchHolidayCalendarCommand>
{
    public SetTaxBranchHolidayCalendarCommandValidator()
    {
        RuleFor(x => x.LegalEntityRefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
        RuleFor(x => x.BranchRefId).NotEmpty().MaximumLength(VillsourceId.KeySizes);
        RuleFor(x => x.HolidayCalendarRefId)
            .MaximumLength(VillsourceId.KeySizes)
            .When(x => !string.IsNullOrWhiteSpace(x.HolidayCalendarRefId));
    }
}
