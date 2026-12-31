using Finbuckle.MultiTenant.Abstractions;
using FSH.Framework.Persistence.Context;
using FSH.Framework.Shared.Multitenancy;
using FSH.Framework.Shared.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Villsource.BuzMag.Approval.Domain.Documents;
using Villsource.BuzMag.Approval.Domain.Identifiers;
using Villsource.Tool.UniqueKey;

namespace Villsource.BuzMag.Approval.Data;

public sealed class ApprovalDbContext(
    IMultiTenantContextAccessor<AppTenantInfo> multiTenantContextAccessor,
    DbContextOptions<ApprovalDbContext> options,
    IOptions<DatabaseOptions> settings,
    IHostEnvironment environment)
    : BaseDbContext(multiTenantContextAccessor, options, settings, environment)
{
    public const string Schema = "approval";

    public DbSet<ApprovalDocument> ApprovalDocuments => Set<ApprovalDocument>();
    public DbSet<ApprovalStage> ApprovalStages => Set<ApprovalStage>();
    public DbSet<ApprovalReview> ApprovalReviews => Set<ApprovalReview>();
    public DbSet<ApprovalLog> ApprovalLogs => Set<ApprovalLog>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        ArgumentNullException.ThrowIfNull(configurationBuilder);
        base.ConfigureConventions(configurationBuilder);

        configurationBuilder.Properties<ApprovalDocumentId>()
            .HaveConversion<ApprovalDocumentId.EfCoreValueConverter>();
        configurationBuilder.Properties<ApprovalStageId>()
            .HaveConversion<ApprovalStageId.EfCoreValueConverter>();
        configurationBuilder.Properties<ApprovalReviewId>()
            .HaveConversion<ApprovalReviewId.EfCoreValueConverter>();
        configurationBuilder.Properties<ApprovalLogId>()
            .HaveConversion<ApprovalLogId.EfCoreValueConverter>();

        configurationBuilder.Properties<ApprovalDocumentRefId>()
            .HaveConversion<ApprovalDocumentRefId.EfCoreValueConverter>()
            .HaveMaxLength(VillsourceId.KeySizes);
        configurationBuilder.Properties<ApprovalStageRefId>()
            .HaveConversion<ApprovalStageRefId.EfCoreValueConverter>()
            .HaveMaxLength(VillsourceId.KeySizes);
        configurationBuilder.Properties<ApprovalReviewRefId>()
            .HaveConversion<ApprovalReviewRefId.EfCoreValueConverter>()
            .HaveMaxLength(VillsourceId.KeySizes);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApprovalDbContext).Assembly);
        // MUST run LAST so BaseDbContext applies tenant isolation + soft-delete filters across all entities.
        base.OnModelCreating(modelBuilder);
    }
}
