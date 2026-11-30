using FluentValidation;
using Villsource.FSH.Modules.Organization.Contracts.Constants;
using Villsource.FSH.Modules.Organization.Contracts.v1.LookupOptions.Queries;
using Villsource.Tool.UniqueKey;

namespace Villsource.FSH.Modules.Organization.Features.v1.LookupOptions.Queries;

internal sealed class LookupOptionsPaginationValidator<T> : AbstractValidator<T>
    where T : ILookupOptionsQuery
{
    public LookupOptionsPaginationValidator()
    {
        RuleFor(x => x.PageNumber)
            .GreaterThanOrEqualTo(1)
            .When(x => x.PageNumber.HasValue);

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, 100)
            .When(x => x.PageSize.HasValue);

        RuleFor(x => x.Sort)
            .MaximumLength(200)
            .When(x => !string.IsNullOrWhiteSpace(x.Sort));

        RuleFor(x => x.Keyword)
            .MaximumLength(100)
            .When(x => !string.IsNullOrWhiteSpace(x.Keyword));
    }
}

public sealed class GetOrganizationUnitTypeLookupOptionsQueryValidator
    : AbstractValidator<GetOrganizationUnitTypeLookupOptionsQuery>
{
    public GetOrganizationUnitTypeLookupOptionsQueryValidator() =>
        Include(new LookupOptionsPaginationValidator<GetOrganizationUnitTypeLookupOptionsQuery>());
}

public sealed class GetJobGradeLookupOptionsQueryValidator
    : AbstractValidator<GetJobGradeLookupOptionsQuery>
{
    public GetJobGradeLookupOptionsQueryValidator() =>
        Include(new LookupOptionsPaginationValidator<GetJobGradeLookupOptionsQuery>());
}

public sealed class GetJobFamilyLookupOptionsQueryValidator
    : AbstractValidator<GetJobFamilyLookupOptionsQuery>
{
    public GetJobFamilyLookupOptionsQueryValidator() =>
        Include(new LookupOptionsPaginationValidator<GetJobFamilyLookupOptionsQuery>());
}

public sealed class GetDocumentTypeLookupOptionsQueryValidator
    : AbstractValidator<GetDocumentTypeLookupOptionsQuery>
{
    public GetDocumentTypeLookupOptionsQueryValidator() =>
        Include(new LookupOptionsPaginationValidator<GetDocumentTypeLookupOptionsQuery>());
}

public sealed class GetPositionLookupOptionsQueryValidator
    : AbstractValidator<GetPositionLookupOptionsQuery>
{
    public GetPositionLookupOptionsQueryValidator()
    {
        Include(new LookupOptionsPaginationValidator<GetPositionLookupOptionsQuery>());
        RuleFor(x => x.OrgUnitRefId)
            .MaximumLength(VillsourceId.KeySizes)
            .When(x => !string.IsNullOrWhiteSpace(x.OrgUnitRefId));
    }
}

public sealed class GetJobLookupOptionsQueryValidator
    : AbstractValidator<GetJobLookupOptionsQuery>
{
    public GetJobLookupOptionsQueryValidator()
    {
        Include(new LookupOptionsPaginationValidator<GetJobLookupOptionsQuery>());
        RuleFor(x => x.JobFamilyRefId)
            .MaximumLength(VillsourceId.KeySizes)
            .When(x => !string.IsNullOrWhiteSpace(x.JobFamilyRefId));
        RuleFor(x => x.JobGradeRefId)
            .MaximumLength(VillsourceId.KeySizes)
            .When(x => !string.IsNullOrWhiteSpace(x.JobGradeRefId));
    }
}

public sealed class GetCostCenterLookupOptionsQueryValidator
    : AbstractValidator<GetCostCenterLookupOptionsQuery>
{
    public GetCostCenterLookupOptionsQueryValidator()
    {
        Include(new LookupOptionsPaginationValidator<GetCostCenterLookupOptionsQuery>());
        RuleFor(x => x.LegalEntityRefId)
            .MaximumLength(VillsourceId.KeySizes)
            .When(x => !string.IsNullOrWhiteSpace(x.LegalEntityRefId));
        RuleFor(x => x.FunctionType)
            .Must(CostCenterFunctionType.IsValidKey)
            .WithMessage($"FunctionType must be one of: {CostCenterFunctionType.AllowedKeysDescription}.")
            .When(x => !string.IsNullOrWhiteSpace(x.FunctionType));
    }
}

public sealed class GetOrganizationUnitLookupOptionsQueryValidator
    : AbstractValidator<GetOrganizationUnitLookupOptionsQuery>
{
    public GetOrganizationUnitLookupOptionsQueryValidator()
    {
        Include(new LookupOptionsPaginationValidator<GetOrganizationUnitLookupOptionsQuery>());
        RuleFor(x => x.LegalEntityRefId)
            .MaximumLength(VillsourceId.KeySizes)
            .When(x => !string.IsNullOrWhiteSpace(x.LegalEntityRefId));
    }
}

public sealed class GetLegalEntityLookupOptionsQueryValidator
    : AbstractValidator<GetLegalEntityLookupOptionsQuery>
{
    public GetLegalEntityLookupOptionsQueryValidator() =>
        Include(new LookupOptionsPaginationValidator<GetLegalEntityLookupOptionsQuery>());
}
