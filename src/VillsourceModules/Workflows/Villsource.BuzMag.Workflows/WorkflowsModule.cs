using Asp.Versioning;
using Elsa.Workflows;
using Elsa.Workflows.Management.Extensions;
using FluentValidation;
using FSH.Framework.Eventing.Abstractions;
using FSH.Framework.Persistence;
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
using Villsource.BuzMag.Workflows.Data;
using Villsource.BuzMag.Workflows.Events;
using Villsource.BuzMag.Workflows.Features.v1.NotifyForAction;
using Villsource.BuzMag.Workflows.Features.v1.NotifyForAction.Resolvers;
using Villsource.BuzMag.Workflows.Features.v1.Tasks.Endpoints;
using Villsource.BuzMag.Workflows.Features.v1.UserActions.Endpoints;
using Villsource.BuzMag.Workflows.Middleware;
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

        builder.Services.Configure<Microsoft.AspNetCore.OpenApi.OpenApiOptions>("v1",
            options => options.AddSchemaTransformer<WorkflowTaskSchemaTransformer>());
        builder.Services.AddHeroDbContext<WorkflowsDbContext>();
        builder.Services.AddScoped<IDbInitializer, WorkflowsDbInitializer>();
        builder.Services.AddScoped<ITaskActions, TaskActions>();
        builder.Services.AddHostedService<WorkflowTaskWorker>();
        builder.Services.AddScoped<WorkflowTaskSync>();
        builder.Services.AddScoped<AssignmentEmailSender>();
        builder.Services.AddScoped<IIntegrationEventHandler<UserActionWorkflowWaited>, AssignmentEmailHandler>();
        builder.Services.AddValidatorsFromAssembly(typeof(WorkflowsModule).Assembly);
        builder.Services.AddScoped<IWorkflowExecutionRunner, WorkflowExecutionRunner>();
        builder.Services.AddScoped<IWorkflowExecutionStopper, WorkflowExecutionStopper>();
        builder.Services.AddScoped<IWorkflowExecutionService, WorkflowExecutionService>();
        builder.Services.AddScoped<NotifyActorResolutionHelper>();
        builder.Services.AddScoped<INotifyActorTargetResolver, DirectUserActorTargetResolver>();
        builder.Services.AddScoped<INotifyActorTargetResolver, DirectEmployeeActorTargetResolver>();
        builder.Services.AddScoped<INotifyActorTargetResolver, DirectManagerActorTargetResolver>();
        builder.Services.AddScoped<INotifyActorTargetResolver, DirectOuManagerActorTargetResolver>();
        builder.Services.AddScoped<INotifyActorTargetResolver, ReportingLineActorTargetResolver>();
        builder.Services.AddScoped<INotifyActorTargetResolver, OuAncestorActorTargetResolver>();
        builder.Services.AddScoped<INotifyActorTargetResolverFactory, NotifyActorTargetResolverFactory>();
        builder.Services.AddScoped<IIntegrationEventHandler<WorkflowStatusUpdatedIntegrationEvent>, WorkflowStatusChannelRouter>();
        builder.Services.AddSingleton<IActivityDescriptorModifier, UserActionEventDescriptorModifier>();
        builder.Services.AddScoped<IPropertyUIHandler, UserActionTypeOptionsProvider>();
        builder.Services.AddScoped<IPropertyUIHandler, UserActorTypeOptionsProvider>();
        builder.Services.AddScoped<IPropertyUIHandler, WorkflowStatusOptionsProvider>();
        builder.Services.AddScoped<IPropertyUIHandler, JsonMetadataCodeEditorOptionsProvider>();
        builder.Services.AddActivitiesFrom<WorkflowsModule>();
    }

    public void ConfigureMiddleware(IApplicationBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);
        app.UseMiddleware<UserActionAuditMiddleware>();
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
        group.MapTaskEndpoints();
    }
}
