using System.Net;
using System.Text.Json;
using FSH.Framework.Web.OpenApi;
using FSH.Framework.Web.Versioning;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Villsource.FSH.Modules.Organization;
using Villsource.Modules.HumanResource;

namespace Villsource.FSH.Modules.Employees.Tests.Endpoints;

public sealed class OpenApiScalarTests
{
    [Fact]
    public async Task Scalar_And_OpenApi_V1_Should_Return_200_With_Employees_Organization_And_HumanResource()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["OpenApiOptions:Title"] = "Villsource BuzMag API",
            ["OpenApiOptions:Description"] = "Test OpenAPI"
        });

        builder.Services.AddRouting();
        builder.Services.AddAuthentication();
        builder.Services.AddAuthorization();
        builder.Services.AddScoped(_ => Substitute.For<ISender>());
        builder.Services.AddScoped(_ => Substitute.For<IMediator>());
        builder.Services.AddHeroVersioning();
        builder.Services.AddHeroOpenApi(builder.Configuration);

        await using var app = builder.Build();
        app.UseRouting();
        app.UseAuthentication();
        app.UseAuthorization();
        app.UseHeroOpenApi();

        new OrganizationModule().MapEndpoints(app);
        new HumanResourceModule().MapEndpoints(app);
        new EmployeesModule().MapEndpoints(app);

        await app.StartAsync();
        using var client = app.GetTestClient();

        var scalarResponse = await client.GetAsync(new Uri("/scalar/", UriKind.Relative));
        scalarResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

        var openApiResponse = await client.GetAsync(new Uri("/openapi/v1.json", UriKind.Relative));
        var openApiBody = await openApiResponse.Content.ReadAsStringAsync();
        openApiResponse.StatusCode.ShouldBe(HttpStatusCode.OK, openApiBody);

        using var doc = JsonDocument.Parse(openApiBody);
        var paths = doc.RootElement.GetProperty("paths");
        paths.TryGetProperty("/api/v1/employee-directory/employees", out _).ShouldBeTrue();
        paths.TryGetProperty("/api/v1/employee-directory/employments", out _).ShouldBeTrue();
        paths.TryGetProperty("/api/v1/employee-directory/contracts", out _).ShouldBeTrue();
        paths.TryGetProperty("/api/v1/employees", out _).ShouldBeTrue();
    }
}
