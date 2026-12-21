using System.Net;
using System.Reflection;
using System.Text.Json;
using FluentValidation;
using FSH.Framework.Core.Domain;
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
using Villsource.FSH.Modules.People.Contracts.Services;
using Villsource.FSH.Modules.People.Tests.Helpers;

namespace Villsource.FSH.Modules.People.Tests.Endpoints;

public sealed class PeopleOpenApiAndArchitectureTests
{
    [Fact]
    public async Task OpenApi_V1_Should_Expose_People_And_Organization_Endpoints()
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
        builder.Services.AddScoped(_ => Substitute.For<IPeopleDirectoryService>());
        builder.Services.AddHeroVersioning();
        builder.Services.AddHeroOpenApi(builder.Configuration);

        await using var app = builder.Build();
        app.UseRouting();
        app.UseAuthentication();
        app.UseAuthorization();
        app.UseHeroOpenApi();

        new OrganizationModule().MapEndpoints(app);
        new PeopleModule().MapEndpoints(app);

        await app.StartAsync();
        using var client = app.GetTestClient();

        var openApiResponse = await client.GetAsync(new Uri("/openapi/v1.json", UriKind.Relative));
        var openApiBody = await openApiResponse.Content.ReadAsStringAsync();
        openApiResponse.StatusCode.ShouldBe(HttpStatusCode.OK, openApiBody);

        using var doc = JsonDocument.Parse(openApiBody);
        var paths = doc.RootElement.GetProperty("paths");
        paths.TryGetProperty("/api/v1/people/persons", out _).ShouldBeTrue();
        paths.TryGetProperty("/api/v1/people/work-relationships/hire", out _).ShouldBeTrue();
        paths.TryGetProperty("/api/v1/people/position-assignments/transfer-primary", out _).ShouldBeTrue();
        paths.TryGetProperty("/api/v1/people/cost-allocations", out _).ShouldBeTrue();
        paths.TryGetProperty("/api/v1/people/transactions", out _).ShouldBeTrue();
    }

    [Fact]
    public void Every_People_Command_And_Paginated_Query_Handler_Should_Have_Validator_And_TenantIsolation()
    {
        var assembly = typeof(PeopleModule).Assembly;
        var validatorTypes = assembly.GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false } &&
                        t.BaseType is { IsGenericType: true } bt &&
                        bt.GetGenericTypeDefinition() == typeof(AbstractValidator<>))
            .Select(t => t.BaseType!.GetGenericArguments()[0])
            .ToHashSet();

        var handlerRequestTypes = assembly.GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false })
            .SelectMany(t => t.GetInterfaces())
            .Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IRequestHandler<,>))
            .Select(i => i.GetGenericArguments()[0])
            .ToList();

        foreach (var reqType in handlerRequestTypes)
        {
            var isCommand = reqType.Name.EndsWith("Command", StringComparison.Ordinal);
            var isPagedQuery = reqType.GetProperties().Any(p => p.Name == "PageNumber" || p.Name == "PageSize");

            if (isCommand || isPagedQuery)
            {
                validatorTypes.ShouldContain(reqType, $"Missing FluentValidation validator for '{reqType.Name}'.");
            }
        }

        // Verify Finbuckle tenant isolation across every entity in PeopleDbContext
        using var ctx = new PeopleTestContextFactory().CreatePeopleContext();
        foreach (var entityType in ctx.Model.GetEntityTypes())
        {
            if (entityType.IsOwned() || entityType.ClrType is null || entityType.FindPrimaryKey() is null) continue;
            if (typeof(IGlobalEntity).IsAssignableFrom(entityType.ClrType)) continue;

            entityType.FindAnnotation("Finbuckle:MultiTenant").ShouldNotBeNull(
                $"Entity '{entityType.ClrType.Name}' in PeopleDbContext is missing Finbuckle multi-tenant isolation.");
        }
    }
}
