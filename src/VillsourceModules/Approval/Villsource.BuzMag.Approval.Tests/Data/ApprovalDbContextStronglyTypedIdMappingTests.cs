using Finbuckle.MultiTenant;
using Finbuckle.MultiTenant.Abstractions;
using FSH.Framework.Shared.Multitenancy;
using FSH.Framework.Shared.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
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
    public void Model_Maps_All_VogenIds_To_Expected_PostgreSql_Columns_And_Converters()
    {
        using ApprovalDbContext dbContext = CreateDbContext();
        IModel model = dbContext.Model;

        IEntityType documentEntity = model.FindEntityType(typeof(ApprovalDocument)).ShouldNotBeNull();
        AssertUuidConverter(documentEntity, nameof(ApprovalDocument.Id), ApprovalDocumentId.NewV7());
        AssertRefIdConverter(documentEntity, nameof(ApprovalDocument.ReferenceId), ApprovalDocumentRefId.Next());

        IEntityType stageEntity = model.FindEntityType(typeof(ApprovalStage)).ShouldNotBeNull();
        AssertUuidConverter(stageEntity, nameof(ApprovalStage.Id), ApprovalStageId.NewV7());
        AssertUuidConverter(stageEntity, nameof(ApprovalStage.ApprovalDocumentId), ApprovalDocumentId.NewV7());
        AssertRefIdConverter(stageEntity, nameof(ApprovalStage.ReferenceId), ApprovalStageRefId.Next());

        IEntityType reviewEntity = model.FindEntityType(typeof(ApprovalReview)).ShouldNotBeNull();
        AssertUuidConverter(reviewEntity, nameof(ApprovalReview.Id), ApprovalReviewId.NewV7());
        AssertUuidConverter(reviewEntity, nameof(ApprovalReview.ApprovalDocumentId), ApprovalDocumentId.NewV7());
        AssertUuidConverter(reviewEntity, nameof(ApprovalReview.ApprovalStageId), ApprovalStageId.NewV7());
        AssertRefIdConverter(reviewEntity, nameof(ApprovalReview.ReferenceId), ApprovalReviewRefId.Next());

        IEntityType logEntity = model.FindEntityType(typeof(ApprovalLog)).ShouldNotBeNull();
        AssertUuidConverter(logEntity, nameof(ApprovalLog.Id), ApprovalLogId.NewV7());
        AssertUuidConverter(logEntity, nameof(ApprovalLog.ApprovalDocumentId), ApprovalDocumentId.NewV7());
        AssertUuidConverter(logEntity, nameof(ApprovalLog.ApprovalStageId), ApprovalStageId.NewV7());
        AssertUuidConverter(logEntity, nameof(ApprovalLog.ApprovalReviewId), ApprovalReviewId.NewV7());
    }

    [Fact]
    public void Queries_Using_VogenIds_Translate_To_PostgreSql_Without_Client_Eval()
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
            select new TestJoinedReview
            {
                Review = review,
                Document = doc,
                Stage = stage,
            })
            .Where(x => x.Document.Source == "Leave" && x.Review.DueAtUtc != null)
            .OrderBy(x => x.Review.DueAtUtc == null)
            .ThenBy(x => x.Review.DueAtUtc)
            .ThenByDescending(x => x.Review.AssignedAtUtc)
            .Select(x => new { x.Review.ReferenceId, DocRefId = x.Document.ReferenceId, StageRefId = x.Stage.ReferenceId })
            .ToQueryString();
        joinSql.ShouldContain("INNER JOIN");
        joinSql.ShouldContain("\"ApprovalDocumentId\"");
        joinSql.ShouldContain("\"ApprovalStageId\"");
        joinSql.ShouldContain("ORDER BY");
    }

    private sealed class TestJoinedReview
    {
        public required ApprovalReview Review { get; init; }
        public required ApprovalDocument Document { get; init; }
        public required ApprovalStage Stage { get; init; }
    }

    private static void AssertUuidConverter<TId>(IEntityType entityType, string propertyName, TId sample)
        where TId : struct
    {
        IProperty property = entityType.FindProperty(propertyName).ShouldNotBeNull();
        property.GetColumnType().ShouldBe("uuid");

        ValueConverter converter = property.GetValueConverter().ShouldNotBeNull();
        converter.ModelClrType.ShouldBe(typeof(TId));
        converter.ProviderClrType.ShouldBe(typeof(Guid));

        object providerValue = converter.ConvertToProvider(sample).ShouldNotBeNull();
        providerValue.ShouldBeOfType<Guid>();
        converter.ConvertFromProvider(providerValue).ShouldBe(sample);
    }

    private static void AssertRefIdConverter<TRefId>(IEntityType entityType, string propertyName, TRefId sample)
        where TRefId : struct
    {
        IProperty property = entityType.FindProperty(propertyName).ShouldNotBeNull();
        property.GetMaxLength().ShouldBe(VillsourceId.KeySizes);
        property.GetColumnType().ShouldBe($"character varying({VillsourceId.KeySizes})");

        ValueConverter converter = property.GetValueConverter().ShouldNotBeNull();
        converter.ModelClrType.ShouldBe(typeof(TRefId));
        converter.ProviderClrType.ShouldBe(typeof(string));

        object providerValue = converter.ConvertToProvider(sample).ShouldNotBeNull();
        providerValue.ShouldBeOfType<string>();
        converter.ConvertFromProvider(providerValue).ShouldBe(sample);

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
