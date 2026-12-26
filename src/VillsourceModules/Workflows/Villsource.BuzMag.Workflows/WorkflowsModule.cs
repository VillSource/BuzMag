using Asp.Versioning;
using Elsa.Workflows.Management.Extensions;
using FluentValidation;
using FSH.Framework.Eventing.Abstractions;
using FSH.Framework.Shared.Constants;
using FSH.Framework.Web.Modules;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Villsource.BuzMag.Workflows.Activities.OptionsProviders;
using Villsource.BuzMag.Workflows.Constants;
using Villsource.BuzMag.Workflows.Contracts.Authorization;
using Villsource.BuzMag.Workflows.Contracts.Events;
using Villsource.BuzMag.Workflows.Contracts.Services;
using Villsource.BuzMag.Workflows.Events;
using Villsource.BuzMag.Workflows.Features.v1.UserActions;
using Villsource.BuzMag.Workflows.Modifiers;
using Villsource.BuzMag.Workflows.Services;

namespace Villsource.BuzMag.Workflows;

/// <summary>
/// Integrates the Elsa workflow engine into BuzMag with custom user action activities and endpoints.
/// </summary>
public sealed class WorkflowsModule : IModule
{
    public void ConfigureServices(IHostApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        PermissionConstants.Register(WorkflowsPermissions.All);

        builder.Services.AddValidatorsFromAssembly(typeof(WorkflowsModule).Assembly);
        builder.Services.AddScoped<IWorkflowExecutionService, WorkflowExecutionService>();
        builder.Services.AddScoped<IIntegrationEventHandler<WorkflowStatusUpdatedIntegrationEvent>, WorkflowStatusChannelRouter>();
        builder.Services.AddSingleton<global::Elsa.Workflows.IActivityDescriptorModifier, UserActionEventDescriptorModifier>();
        builder.Services.AddScoped<global::Elsa.Workflows.IPropertyUIHandler, UserActionTypeOptionsProvider>();
        builder.Services.AddScoped<global::Elsa.Workflows.IPropertyUIHandler, WorkflowStatusOptionsProvider>();
        builder.Services.AddScoped<global::Elsa.Workflows.IPropertyUIHandler, JsonMetadataCodeEditorOptionsProvider>();
        builder.Services.AddActivitiesFrom<WorkflowsModule>();
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        var versionSet = endpoints.NewApiVersionSet()
            .HasApiVersion(new ApiVersion(1))
            .ReportApiVersions()
            .Build();

        var group = endpoints.MapGroup("api/v{version:apiVersion}/workflows")
            .WithTags(ApiTags.Workflows)
            .WithApiVersionSet(versionSet)
            .RequireAuthorization();

        group.MapUserActionEndpoints();
    }
}
