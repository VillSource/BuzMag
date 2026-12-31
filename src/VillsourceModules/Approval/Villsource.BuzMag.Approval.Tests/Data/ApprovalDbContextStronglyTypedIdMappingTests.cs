using Finbuckle.MultiTenant;
using Finbuckle.MultiTenant.Abstractions;
using FSH.Framework.Shared.Multitenancy;
using FSH.Framework.Shared.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Shouldly;
using Villsource.BuzMag.Approval.Contracts.Constants;
using Villsource.BuzMag.Approval.Data;
using Villsource.BuzMag.Approval.Domain.Documents;
using Villsource.BuzMag.Approval.Domain.Identifiers;
using Villsource.Tool.UniqueKey;
using Xunit;

namespace Villsource.BuzMag.Approval.Tests.Data;

public sealed class ApprovalDbContextStronglyTypedIdMappingTests
{
    [Fact]
    public void Model_Maps_All_StronglyTypedIds_To_Expected_PostgreSql_Columns_And_Converters()
    {
        using ApprovalDbContext dbContext = CreateDbContext();
        IModel model = dbContext.Model;

        IEntityType documentEntity = model.FindEntityType(typeof(ApprovalDocument)).ShouldNotBeNull();
        AssertUuidConverter<ApprovalDocumentId.EfCoreValueConverter>(documentEntity, nameof(ApprovalDocument.Id));
        AssertRefIdConverter<ApprovalDocumentRefId.EfCoreValueConverter>(documentEntity, nameof(ApprovalDocument.ReferenceId));

        IEntityType stageEntity = model.FindEntityType(typeof(ApprovalStage)).ShouldNotBeNull();
        AssertUuidConverter<ApprovalStageId.EfCoreValueConverter>(stageEntity, nameof(ApprovalStage.Id));
        AssertUuidConverter<ApprovalDocumentId.EfCoreValueConverter>(stageEntity, nameof(ApprovalStage.ApprovalDocumentId));
        AssertRefIdConverter<ApprovalStageRefId.EfCoreValueConverter>(stageEntity, nameof(ApprovalStage.ReferenceId));

        IEntityType reviewEntity = model.FindEntityType(typeof(ApprovalReview)).ShouldNotBeNull();
        AssertUuidConverter<ApprovalReviewId.EfCoreValueConverter>(reviewEntity, nameof(ApprovalReview.Id));
        AssertUuidConverter<ApprovalDocumentId.EfCoreValueConverter>(reviewEntity, nameof(ApprovalReview.ApprovalDocumentId));
        AssertUuidConverter<ApprovalStageId.EfCoreValueConverter>(reviewEntity, nameof(ApprovalReview.ApprovalStageId));
        AssertRefIdConverter<ApprovalReviewRefId.EfCoreValueConverter>(reviewEntity, nameof(ApprovalReview.ReferenceId));

        IEntityType logEntity = model.FindEntityType(typeof(ApprovalLog)).ShouldNotBeNull();
        AssertUuidConverter<ApprovalLogId.EfCoreValueConverter>(logEntity, nameof(ApprovalLog.Id));
        AssertUuidConverter<ApprovalDocumentId.EfCoreValueConverter>(logEntity, nameof(ApprovalLog.ApprovalDocumentId));
        AssertUuidConverter<ApprovalStageId.EfCoreValueConverter>(logEntity, nameof(ApprovalLog.ApprovalStageId));
        AssertUuidConverter<ApprovalReviewId.EfCoreValueConverter>(logEntity, nameof(ApprovalLog.ApprovalReviewId));
    }

    [Fact]
    public void Queries_Using_StronglyTypedIds_Translate_To_PostgreSql_Without_Client_Eval()
    {
        using ApprovalDbContext dbContext = CreateDbContext();

        ApprovalDocumentRefId docRefId = ApprovalDocumentRefId.Next();
        string byRefSql = dbContext.ApprovalDocuments
            .AsNoTracking()
            .Where(x => x.ReferenceId == docRefId)
            .ToQueryString();
        byRefSql.ShouldContain("\"ReferenceId\" =");

        ApprovalDocumentId[] docIds = [ApprovalDocumentId.NewV7(), ApprovalDocumentId.NewV7()];
        string containsSql = dbContext.ApprovalReviews
            .AsNoTracking()
            .Where(r => docIds.Contains(r.ApprovalDocumentId) && r.Status == ApprovalReviewStatus.Pending)
            .Select(r => new { r.ApprovalDocumentId, r.ReviewerName })
            .ToQueryString();
        containsSql.ShouldContain("\"ApprovalDocumentId\"");

        string joinSql = (
            from review in dbContext.ApprovalReviews.AsNoTracking()
            join doc in dbContext.ApprovalDocuments.AsNoTracking() on review.ApprovalDocumentId equals doc.Id
            join stage in dbContext.ApprovalStages.AsNoTracking() on review.ApprovalStageId equals stage.Id
            orderby doc.SubmittedAtUtc descending, doc.Id descending
            select new { review.ReferenceId, DocRefId = doc.ReferenceId, StageRefId = stage.ReferenceId })
            .ToQueryString();
        joinSql.ShouldContain("INNER JOIN");
        joinSql.ShouldContain("\"ApprovalDocumentId\"");
        joinSql.ShouldContain("\"ApprovalStageId\"");
    }

    private static void AssertUuidConverter<TConverter>(IEntityType entityType, string propertyName)
    {
        IProperty property = entityType.FindProperty(propertyName).ShouldNotBeNull();
        property.GetColumnType().ShouldBe("uuid");
        property.GetValueConverter().ShouldBeOfType<TConverter>();
    }

    private static void AssertRefIdConverter<TConverter>(IEntityType entityType, string propertyName)
    {
        IProperty property = entityType.FindProperty(propertyName).ShouldNotBeNull();
        property.GetMaxLength().ShouldBe(VillsourceId.KeySizes);
        property.GetColumnType().ShouldBe($"character varying({VillsourceId.KeySizes})");
        property.GetValueConverter().ShouldBeOfType<TConverter>();

        bool hasUniqueTenantRefIndex = entityType.GetIndexes().Any(index =>
            index.IsUnique &&
            index.Properties.Count == 2 &&
            index.Properties[0].Name == "TenantId" &&
            index.Properties[1].Name == propertyName);
        hasUniqueTenantRefIndex.ShouldBeTrue();
    }

    private static ApprovalDbContext CreateDbContext()
    {
        DbContextOptions<ApprovalDbContext> options = new DbContextOptionsBuilder<ApprovalDbContext>()
            .UseNpgsql("Host=localhost;Database=buzmag_unit_test;Username=postgres;Password=postgres")
            .Options;

        IMultiTenantContextAccessor<AppTenantInfo> tenantAccessor = new TestMultiTenantContextAccessor(
            new MultiTenantContext<AppTenantInfo>(new AppTenantInfo
            {
                Id = "root",
                Identifier = "root",
                Name = "Root",
            }));

        IOptions<DatabaseOptions> dbOptions = Options.Create(new DatabaseOptions
        {
            Provider = DbProviders.PostgreSQL,
            ConnectionString = "Host=localhost;Database=buzmag_unit_test;Username=postgres;Password=postgres",
        });

        return new ApprovalDbContext(tenantAccessor, options, dbOptions, new TestHostEnvironment());
    }

    private sealed class TestMultiTenantContextAccessor(IMultiTenantContext<AppTenantInfo> context)
        : IMultiTenantContextAccessor<AppTenantInfo>
    {
        public IMultiTenantContext<AppTenantInfo> MultiTenantContext => context;

        IMultiTenantContext IMultiTenantContextAccessor.MultiTenantContext => context;
    }

    private sealed class TestHostEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Development;
        public string ApplicationName { get; set; } = "Approval.Tests";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
