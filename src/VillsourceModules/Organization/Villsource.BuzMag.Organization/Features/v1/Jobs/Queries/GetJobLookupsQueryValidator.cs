using FluentValidation;
using Villsource.BuzMag.Organization.Contracts.v1.Jobs.Queries;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.Organization.Features.v1.Jobs;

public sealed class GetJobLookupsQueryValidator : AbstractValidator<GetJobLookupsQuery>
{
    public GetJobLookupsQueryValidator() =>
        RuleFor(x => x.JobFamilyRefId).MaximumLength(VillsourceId.KeySizes).When(x => !string.IsNullOrWhiteSpace(x.JobFamilyRefId));
}