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
using Villsource.FSH.Modules.Organization.Contracts.Constants;
using Villsource.FSH.Modules.Organization.Contracts.Events;
using Villsource.FSH.Modules.Organization.Contracts.Services;
using Villsource.FSH.Modules.People.Constants;
using Villsource.FSH.Modules.People.Contracts.Authorization;
using Villsource.FSH.Modules.People.Contracts.Services;
using Villsource.FSH.Modules.People.Data;
using Villsource.FSH.Modules.People.Events;
using Villsource.FSH.Modules.People.Features.v1.CostAllocations.Endpoints;
using Villsource.FSH.Modules.People.Features.v1.Directory.Endpoints;
using Villsource.FSH.Modules.People.Features.v1.Options.Endpoints;
using Villsource.FSH.Modules.People.Features.v1.Persons.Endpoints;
using Villsource.FSH.Modules.People.Features.v1.PositionAssignments.Endpoints;
using Villsource.FSH.Modules.People.Features.v1.Transactions.Endpoints;
using Villsource.FSH.Modules.People.Features.v1.WorkRelationships.Endpoints;
using Villsource.FSH.Modules.People.Jobs;
using Villsource.FSH.Modules.People.Services;

namespace Villsource.FSH.Modules.People;

public sealed class PeopleModule : IModule
{
    public void ConfigureServices(IHostApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        PermissionConstants.Register(PeoplePermissions.All);

        builder.Services.AddHeroDbContext<PeopleDbContext>();
        builder.Services.AddScoped<IDbInitializer, PeopleDbInitializer>();

        builder.Services.AddScoped<IOrganizationReferenceValidator, OrganizationReferenceValidator>();
        builder.Services.AddScoped<IWorkRelationshipAggregateLoader, WorkRelationshipAggregateLoader>();
        builder.Services.AddScoped<IWorkforceTransactionRecorder, WorkforceTransactionRecorder>();
        builder.Services.AddScoped<IPeopleDirectoryService, PeopleDirectoryService>();
        builder.Services.AddScoped<IWorkerCostingResolver, WorkerCostingResolver>();
        builder.Services.AddScoped<IPositionOccupancyProvider, PositionOccupancyProvider>();
        builder.Services.AddScoped<IPeopleEffectiveStateSyncJob, PeopleEffectiveStateSyncJob>();
        builder.Services.AddScoped<IIntegrationEventHandler<PositionDeactivatedIntegrationEvent>, OrganizationPositionSyncHandler>();

        builder.Services.AddValidatorsFromAssembly(typeof(PeopleModule).Assembly, ServiceLifetime.Singleton);

        DocumentTypeConstants.Register([
            new("PA", "Personnel Action", "People"),
            new("TRF", "Position Transfer", "People"),
            new("PRM", "Worker Promotion", "People"),
            new("TRM", "Worker Termination", "People")
        ]);

        builder.Services.AddHealthChecks().AddDbContextCheck<PeopleDbContext>(
            name: "db:people",
            failureStatus: HealthStatus.Unhealthy);
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        var versionSet = endpoints.NewApiVersionSet()
            .HasApiVersion(new ApiVersion(1))
            .ReportApiVersions()
            .Build();

        var group = endpoints.MapGroup("api/v{version:apiVersion}/people")
            .WithTags(ApiTags.People)
            .WithApiVersionSet(versionSet);

        group.MapPersonEndpoints();
        group.MapWorkRelationshipEndpoints();
        group.MapPositionAssignmentEndpoints();
        group.MapCostAllocationEndpoints();
        group.MapWorkforceTransactionEndpoints();
        group.MapPeopleDirectoryEndpoints();
        group.MapPeopleOptionEndpoints();
    }
}
