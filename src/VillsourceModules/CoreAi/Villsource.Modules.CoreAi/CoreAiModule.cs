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
using Microsoft.SemanticKernel;
using Villsource.Modules.CoreAi.Constants;
using Villsource.Modules.CoreAi.Contracts.Authorization;
using Villsource.Modules.CoreAi.Data;
using Villsource.Modules.CoreAi.Features.v1;
using Villsource.Modules.CoreAi.Features.v1.Chats;
using Villsource.Modules.CoreAi.Features.v1.Chats.Endpoints;
using Villsource.Modules.CoreAi.Features.v1.ModelConfigs;
using Villsource.Modules.CoreAi.Features.v1.ModelConfigs.Endpoints;
using Villsource.Modules.CoreAi.Services;

namespace Villsource.Modules.CoreAi;

public sealed class CoreAiModule : IModule
{
    public void ConfigureServices(IHostApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        PermissionConstants.Register(CoreAiPermissions.All);

        builder.Services.AddHeroDbContext<CoreAiDbContext>();
        builder.Services.AddScoped<IDbInitializer, CoreAiDbInitializer>();
        builder.Services.AddValidatorsFromAssembly(typeof(CoreAiModule).Assembly);

        builder.Services.AddHttpClient(AiKernelFactory.HttpClientName, client =>
        {
            client.Timeout = Timeout.InfiniteTimeSpan;
        });
        builder.Services.AddSingleton<IAiApiKeyProtector, AiApiKeyProtector>();
        builder.Services.AddScoped<IAiKernelFactory, AiKernelFactory>();
        builder.Services.AddHealthChecks().AddDbContextCheck<CoreAiDbContext>(
            name: "db:CoreAi",
            failureStatus: HealthStatus.Unhealthy);
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        var versionSet = endpoints.NewApiVersionSet()
            .HasApiVersion(new ApiVersion(1))
            .ReportApiVersions()
            .Build();

        var group = endpoints.MapGroup("api/v{version:apiVersion}/CoreAi")
            .WithTags(ApiTags.CoreAi)
            .WithApiVersionSet(versionSet)
            .RequireAuthorization();

        group.MapModelConfigEndpoints();
        group.MapChatEndpoints();
    }
}