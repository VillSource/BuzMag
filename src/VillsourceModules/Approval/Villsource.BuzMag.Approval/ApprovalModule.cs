using Asp.Versioning;
using FluentValidation;
using FSH.Framework.Persistence;
using FSH.Framework.Shared.Constants;
using FSH.Framework.Web.Modules;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;
using Villsource.BuzMag.Approval.Constants;
using Villsource.BuzMag.Approval.Contracts.Authorization;
using Villsource.BuzMag.Approval.Contracts.Services;
using Villsource.BuzMag.Approval.Data;
using Villsource.BuzMag.Approval.Features.v1.Endpoints;
using Villsource.BuzMag.Approval.Services;

namespace Villsource.BuzMag.Approval;

public sealed class ApprovalModule : IModule
{
    public void ConfigureServices(IHostApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        PermissionConstants.Register(ApprovalPermissions.All);

        builder.Services.AddHeroDbContext<ApprovalDbContext>();
        builder.Services.AddScoped<IDbInitializer, ApprovalDbInitializer>();
        builder.Services.AddValidatorsFromAssembly(typeof(ApprovalModule).Assembly, ServiceLifetime.Singleton);

        builder.Services.AddScoped<IApprovalService, ApprovalService>();
        builder.Services.AddScoped<IApproverResolverService, ApproverResolverService>();
        builder.Services.AddScoped<IApprovalRuntimeBridge, ApprovalRuntimeBridge>();
        builder.Services.AddScoped<IApprovalDecisionService, ApprovalDecisionService>();

        builder.Services.AddHealthChecks().AddDbContextCheck<ApprovalDbContext>(
            name: "db:approval",
            failureStatus: HealthStatus.Unhealthy);
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        var versionSet = endpoints.NewApiVersionSet()
            .HasApiVersion(new ApiVersion(1))
            .ReportApiVersions()
            .Build();

        RouteGroupBuilder group = endpoints.MapGroup("api/v{version:apiVersion}/approvals")
            .WithTags(ApiTags.Approvals)
            .WithApiVersionSet(versionSet);

        group.MapApprovalEndpoints();
    }
}
