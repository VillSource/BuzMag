using Asp.Versioning;
using FluentValidation;
using FSH.Framework.Eventing.Abstractions;
using FSH.Framework.Persistence;
using FSH.Framework.Shared.Constants;
using FSH.Framework.Web.Modules;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;
using Villsource.BuzMag.Leave.Constants;
using Villsource.BuzMag.Leave.Contracts.Authorization;
using Villsource.BuzMag.Leave.Contracts.Constants;
using Villsource.BuzMag.Leave.Data;
using Villsource.BuzMag.Leave.Events;
using Villsource.BuzMag.Leave.Features.v1.EnumOptions;
using Villsource.BuzMag.Leave.Features.v1.LeaveBalances;
using Villsource.BuzMag.Leave.Features.v1.LeavePolicies;
using Villsource.BuzMag.Leave.Features.v1.LeaveTypes;
using Villsource.BuzMag.Leave.Features.v1.LookupOptions;
using Villsource.BuzMag.Leave.Features.v1.Requests;
using Villsource.BuzMag.Leave.Features.v1.WorkflowBindings;
using Villsource.BuzMag.Leave.Services;
using Villsource.BuzMag.Leave.Services.Workflows;
using Villsource.BuzMag.MasterData.Contracts.Documents;
using Villsource.BuzMag.TimeAttendance.Contracts.Events;
using Villsource.BuzMag.Approval.Contracts.Events;

namespace Villsource.BuzMag.Leave;

public sealed class LeaveModule : IModule
{
    public void ConfigureServices(IHostApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        PermissionConstants.Register(LeavePermissions.All);

        builder.Services.AddHeroDbContext<LeaveDbContext>();
        builder.Services.AddScoped<IDbInitializer, LeaveDbInitializer>();
        builder.Services.AddSingleton<ILeaveBalanceLockProvider, LeaveBalanceLockProvider>();
        builder.Services.AddScoped<ILeaveBalanceTransactionCoordinator, LeaveBalanceTransactionCoordinator>();
        builder.Services.AddScoped<ILeaveCalculationService, LeaveCalculationService>();
        builder.Services.AddScoped<ILeaveWorkflowBindingResolver, LeaveWorkflowBindingResolver>();
        builder.Services.AddScoped<ILeaveActorResolver, LeaveActorResolver>();
        builder.Services.AddScoped<ILeaveWorkflowDispatcher, LeaveWorkflowDispatcher>();
        builder.Services.AddScoped<ILeaveIntegrationEventPublisher, LeaveIntegrationEventPublisher>();
        builder.Services.AddScoped<ILeaveWorkflowCorrelationResolver, LeaveWorkflowCorrelationResolver>();
        builder.Services.AddScoped<IIntegrationEventHandler<HolidayWorkConfirmedIntegrationEvent>, HolidayWorkConfirmedIntegrationEventHandler>();
        builder.Services.AddScoped<IIntegrationEventHandler<ApprovalCompletedIntegrationEvent>, LeaveRequestWorkflowStatusHandler>();
        builder.Services.AddValidatorsFromAssembly(typeof(LeaveModule).Assembly, ServiceLifetime.Singleton);

        builder.Services.AddDocumentTypes(
            new DocumentTypeDefinition(
                LeaveModuleConstants.LeaveRequestDocumentTypeCode,
                LeaveModuleConstants.LeaveRequestDocumentTypeName,
                LeaveModuleConstants.ModuleName));

        builder.Services.AddHealthChecks().AddDbContextCheck<LeaveDbContext>(
            name: "db:leave",
            failureStatus: HealthStatus.Unhealthy);
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        var versionSet = endpoints.NewApiVersionSet()
            .HasApiVersion(new ApiVersion(1))
            .ReportApiVersions()
            .Build();

        var group = endpoints.MapGroup("api/v{version:apiVersion}/leave")
            .WithTags(ApiTags.Leave)
            .WithApiVersionSet(versionSet);

        group.MapLeaveTypeEndpoints();
        group.MapLeavePolicyEndpoints();
        group.MapLeaveBalanceEndpoints();
        group.MapWorkflowBindingEndpoints();
        group.MapLeaveRequestEndpoints();

        group.MapLeaveEnumOptionEndpoints();
        group.MapLeaveLookupOptionEndpoints();
    }
}
