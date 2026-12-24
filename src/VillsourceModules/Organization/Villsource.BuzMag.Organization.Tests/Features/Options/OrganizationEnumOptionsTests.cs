using Villsource.BuzMag.MasterData.Contracts.Documents;
using Villsource.BuzMag.Organization.Contracts.Constants;
using Villsource.BuzMag.Organization.Contracts.v1.EnumOptions.Queries;
using Villsource.BuzMag.Organization.Features.v1.EnumOptions.Queries;

namespace Villsource.BuzMag.Organization.Tests.Features.Options;

public sealed class OrganizationEnumOptionsTests
{
    [Fact]
    public async Task CostCenterFunctionTypeHandler_Should_Return_UnifiedOptionItems_And_Filter_By_Keyword()
    {
        var handler = new GetCostCenterFunctionTypeEnumOptionsQueryHandler();

        var all = await handler.Handle(new GetCostCenterFunctionTypeEnumOptionsQuery(), CancellationToken.None);
        all.Count.ShouldBe(CostCenterFunctionType.Items.Count);
        all.All(x => !x.Disable).ShouldBeTrue();

        var rAndD = all.FirstOrDefault(x => x.Value == CostCenterFunctionType.ResearchAndDevelopment.Key);
        rAndD.ShouldNotBeNull();
        rAndD.Label.ShouldBe(CostCenterFunctionType.ResearchAndDevelopment.DisplayName);
        rAndD.Description.ShouldBe(CostCenterFunctionType.ResearchAndDevelopment.FinancialStatementLine);
        rAndD.Metadata["financialStatementLine"].ShouldBe("OPEX_RND");
        rAndD.Metadata["isDirectOperatingCost"].ShouldBe(false);
        rAndD.Metadata["requiresPeriodEndAllocation"].ShouldBe(false);

        var filtered = await handler.Handle(
            new GetCostCenterFunctionTypeEnumOptionsQuery("Shared"),
            CancellationToken.None);
        filtered.Count.ShouldBe(1);
        filtered[0].Value.ShouldBe(CostCenterFunctionType.SharedServices.Key);
    }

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
    public async Task DocumentTypeEnumHandler_Should_Return_Registered_DocumentTypes()
    {
        var registry = new StubDocumentTypeRegistry(
        [
            new DocumentTypeDefinition("TEST_ENUM_PO", "Purchase Order", "Procurement", "Standard PO document"),
            new DocumentTypeDefinition("TEST_ENUM_LEAVE", "Leave Request", "HumanResource", "Employee leave application")
        ]);

        var handler = new GetDocumentTypeEnumOptionsQueryHandler(registry);
        var result = await handler.Handle(new GetDocumentTypeEnumOptionsQuery("Purchase"), CancellationToken.None);

        var po = result.FirstOrDefault(x => x.Value == "TEST_ENUM_PO");
        po.ShouldNotBeNull();
        po.Label.ShouldBe("Purchase Order");
        po.Description.ShouldBe("Standard PO document");
        po.Disable.ShouldBeFalse();
        po.Metadata["code"].ShouldBe("TEST_ENUM_PO");
        po.Metadata["moduleName"].ShouldBe("Procurement");
    }

    private sealed class StubDocumentTypeRegistry(IReadOnlyList<DocumentTypeDefinition> items) : IDocumentTypeRegistry
    {
        public IReadOnlyList<DocumentTypeDefinition> All => items;
        public DocumentTypeDefinition? Resolve(string code)
            => items.FirstOrDefault(i => string.Equals(i.Code, code, StringComparison.OrdinalIgnoreCase));
        public bool Exists(string code) => Resolve(code) is not null;
    }

    [Fact]
    public void Validators_Should_Enforce_Keyword_Length()
    {
        var longKeyword = new string('a', 101);

        new GetCostCenterFunctionTypeEnumOptionsQueryValidator()
            .Validate(new GetCostCenterFunctionTypeEnumOptionsQuery("valid")).IsValid.ShouldBeTrue();
        new GetCostCenterFunctionTypeEnumOptionsQueryValidator()
            .Validate(new GetCostCenterFunctionTypeEnumOptionsQuery(longKeyword)).IsValid.ShouldBeFalse();

        new GetDocumentTypeEnumOptionsQueryValidator()
            .Validate(new GetDocumentTypeEnumOptionsQuery("valid")).IsValid.ShouldBeTrue();
        new GetDocumentTypeEnumOptionsQueryValidator()
            .Validate(new GetDocumentTypeEnumOptionsQuery(longKeyword)).IsValid.ShouldBeFalse();

        new GetJobLevelCategoryEnumOptionsQueryValidator()
            .Validate(new GetJobLevelCategoryEnumOptionsQuery("valid")).IsValid.ShouldBeTrue();
        new GetJobLevelCategoryEnumOptionsQueryValidator()
            .Validate(new GetJobLevelCategoryEnumOptionsQuery(longKeyword)).IsValid.ShouldBeFalse();
    }
}
