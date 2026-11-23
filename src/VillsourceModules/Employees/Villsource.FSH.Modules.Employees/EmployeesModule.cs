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
using Villsource.FSH.Modules.Employees.Constants;
using Villsource.FSH.Modules.Employees.Contracts.Authorization;
using Villsource.FSH.Modules.Employees.Contracts.Services;
using Villsource.FSH.Modules.Employees.Data;
using Villsource.FSH.Modules.Employees.Features.v1.Contracts.Endpoints;
using Villsource.FSH.Modules.Employees.Features.v1.Employees.Endpoints;
using Villsource.FSH.Modules.Employees.Features.v1.Employments.Endpoints;
using Villsource.FSH.Modules.Employees.Services;
using Villsource.FSH.Modules.Organization.Contracts.Constants;
using Villsource.FSH.Modules.Organization.Contracts.Services;

namespace Villsource.FSH.Modules.Employees;

public sealed class EmployeesModule : IModule
{
    public void ConfigureServices(IHostApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        PermissionConstants.Register(EmployeesPermissions.All);

        builder.Services.AddHeroDbContext<EmployeesDbContext>();
        builder.Services.AddScoped<IDbInitializer, EmployeesDbInitializer>();
        builder.Services.AddScoped<IEmployeeDirectoryService, EmployeeDirectoryService>();
        builder.Services.AddScoped<IPositionOccupancyProvider, PositionOccupancyProvider>();
        builder.Services.AddValidatorsFromAssembly(typeof(EmployeesModule).Assembly);
        
        DocumentTypeConstants.Register([new("CTR", "Contract", "Employee")]);

        builder.Services.AddHealthChecks().AddDbContextCheck<EmployeesDbContext>(
            name: "db:employees",
            failureStatus: HealthStatus.Unhealthy);
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        var versionSet = endpoints.NewApiVersionSet()
            .HasApiVersion(new ApiVersion(1))
            .ReportApiVersions()
            .Build();

        var group = endpoints.MapGroup("api/v{version:apiVersion}/employee-directory")
            .WithTags(ApiTags.Employees)
            .WithApiVersionSet(versionSet);

        group.MapEmployeeEndpoints();
        group.MapEmploymentEndpoints();
        group.MapContractEndpoints();
    }
}
