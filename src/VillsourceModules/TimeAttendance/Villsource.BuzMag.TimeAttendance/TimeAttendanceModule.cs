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
using Villsource.BuzMag.TimeAttendance.Constants;
using Villsource.BuzMag.TimeAttendance.Contracts.Authorization;
using Villsource.BuzMag.TimeAttendance.Data;
using Villsource.BuzMag.TimeAttendance.Features.v1.Assignments;
using Villsource.BuzMag.TimeAttendance.Features.v1.EnumOptions;
using Villsource.BuzMag.TimeAttendance.Features.v1.LookupOptions;
using Villsource.BuzMag.TimeAttendance.Features.v1.Roster;
using Villsource.BuzMag.TimeAttendance.Features.v1.ScheduleResolution;
using Villsource.BuzMag.TimeAttendance.Features.v1.ScheduleTemplates;
using Villsource.BuzMag.TimeAttendance.Features.v1.Shifts;
using Villsource.BuzMag.TimeAttendance.Services;

namespace Villsource.BuzMag.TimeAttendance;

public sealed class TimeAttendanceModule : IModule
{
    public void ConfigureServices(IHostApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        PermissionConstants.Register(TimeAttendancePermissions.All);

        builder.Services.AddHeroDbContext<TimeAttendanceDbContext>();
        builder.Services.AddScoped<IDbInitializer, TimeAttendanceDbInitializer>();
        builder.Services.AddScoped<IEffectiveScheduleResolver, EffectiveScheduleResolver>();

        builder.Services.AddValidatorsFromAssembly(typeof(TimeAttendanceModule).Assembly, ServiceLifetime.Singleton);

        builder.Services.AddHealthChecks().AddDbContextCheck<TimeAttendanceDbContext>(
            name: "db:timeattendance",
            failureStatus: HealthStatus.Unhealthy);
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        var versionSet = endpoints.NewApiVersionSet()
            .HasApiVersion(new ApiVersion(1))
            .ReportApiVersions()
            .Build();

        var group = endpoints.MapGroup("api/v{version:apiVersion}/time-attendance")
            .WithTags(ApiTags.TimeAttendance)
            .WithApiVersionSet(versionSet);

        group.MapShiftEndpoints();
        group.MapScheduleTemplateEndpoints();
        group.MapAssignmentEndpoints();
        group.MapRosterEndpoints();
        group.MapScheduleResolutionEndpoints();

        group.MapTimeAttendanceEnumOptionEndpoints();
        group.MapTimeAttendanceLookupOptionEndpoints();
    }
}
