using Villsource.BuzMag.Organization.Contracts.Constants;
using Villsource.BuzMag.Organization.Contracts.v1.EnumOptions.Queries;
using Villsource.BuzMag.Organization.Features.v1.EnumOptions.Queries;

namespace Villsource.BuzMag.Organization.Tests.Features.Options;

public sealed class OrganizationEnumOptionsTests
{
    [Fact]
    public async Task JobLevelCategoryHandler_Should_Return_Ordered_UnifiedOptionItems()
    {
        var handler = new GetJobLevelCategoryEnumOptionsQueryHandler();

        var result = await handler.Handle(new GetJobLevelCategoryEnumOptionsQuery(), CancellationToken.None);

        result.Select(x => x.Value).ShouldBe(
        [
            JobLevelCategory.Operational.Key,
            JobLevelCategory.Supervisory.Key,
            JobLevelCategory.Management.Key,
            JobLevelCategory.Executive.Key
        ]);

        result[0].Label.ShouldBe("Operational");
        result[0].Description.ShouldBeNull();
        result[0].Disable.ShouldBeFalse();
        result[0].Metadata["sortOrder"].ShouldBe(1);
    }

    [Fact]
    public void Validators_Should_Enforce_Keyword_Length()
    {
        var longKeyword = new string('a', 101);

        new GetJobLevelCategoryEnumOptionsQueryValidator()
            .Validate(new GetJobLevelCategoryEnumOptionsQuery("valid")).IsValid.ShouldBeTrue();
        new GetJobLevelCategoryEnumOptionsQueryValidator()
            .Validate(new GetJobLevelCategoryEnumOptionsQuery(longKeyword)).IsValid.ShouldBeFalse();
    }
}
