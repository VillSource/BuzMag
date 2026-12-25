using Shouldly;
using Villsource.BuzMag.MasterData.Contracts.Constants;
using Villsource.BuzMag.MasterData.Contracts.v1.EnumOptions.Queries;
using Villsource.BuzMag.MasterData.Features.v1.EnumOptions.Queries;
using Xunit;

namespace Villsource.BuzMag.MasterData.Tests.Services;

public sealed class MasterDataMovedEnumOptionsTests
{
    [Fact]
    public async Task GenderEnumHandler_Should_Return_Ordered_Options_And_Filter()
    {
        var handler = new GetGenderEnumOptionsQueryHandler();

        var all = await handler.Handle(new GetGenderEnumOptionsQuery(), CancellationToken.None);
        all.Select(x => x.Value).ShouldBe(
        [
            Gender.Unspecified.Key,
            Gender.Male.Key,
            Gender.Female.Key,
            Gender.NonBinary.Key,
            Gender.Other.Key
        ]);

        var filtered = await handler.Handle(new GetGenderEnumOptionsQuery("female"), CancellationToken.None);
        filtered.Count.ShouldBe(1);
        filtered[0].Value.ShouldBe(Gender.Female.Key);
        filtered[0].Metadata["sortOrder"].ShouldBe(3);
    }

    [Fact]
    public async Task IdentificationTypeEnumHandler_Should_Return_Ordered_Options_And_Filter()
    {
        var handler = new GetIdentificationTypeEnumOptionsQueryHandler();

        var all = await handler.Handle(new GetIdentificationTypeEnumOptionsQuery(), CancellationToken.None);
        all.Count.ShouldBe(IdentificationType.Items.Count);
        all[0].Value.ShouldBe(IdentificationType.NationalId.Key);

        var filtered = await handler.Handle(new GetIdentificationTypeEnumOptionsQuery("passport"), CancellationToken.None);
        filtered.Count.ShouldBe(1);
        filtered[0].Value.ShouldBe(IdentificationType.Passport.Key);
        filtered[0].Metadata["sortOrder"].ShouldBe(2);
    }

    [Fact]
    public async Task CostCenterFunctionTypeEnumHandler_Should_Return_Metadata_And_Filter()
    {
        var handler = new GetCostCenterFunctionTypeEnumOptionsQueryHandler();

        var all = await handler.Handle(new GetCostCenterFunctionTypeEnumOptionsQuery(), CancellationToken.None);
        all.Count.ShouldBe(CostCenterFunctionType.Items.Count);
        all.All(x => !x.Disable).ShouldBeTrue();

        var rnd = all.FirstOrDefault(x => x.Value == CostCenterFunctionType.ResearchAndDevelopment.Key);
        rnd.ShouldNotBeNull();
        rnd.Label.ShouldBe(CostCenterFunctionType.ResearchAndDevelopment.DisplayName);
        rnd.Description.ShouldBe(CostCenterFunctionType.ResearchAndDevelopment.FinancialStatementLine);
        rnd.Metadata["financialStatementLine"].ShouldBe("OPEX_RND");
        rnd.Metadata["isDirectOperatingCost"].ShouldBe(false);
        rnd.Metadata["requiresPeriodEndAllocation"].ShouldBe(false);

        var filtered = await handler.Handle(new GetCostCenterFunctionTypeEnumOptionsQuery("Shared"), CancellationToken.None);
        filtered.Count.ShouldBe(1);
        filtered[0].Value.ShouldBe(CostCenterFunctionType.SharedServices.Key);
    }
}
