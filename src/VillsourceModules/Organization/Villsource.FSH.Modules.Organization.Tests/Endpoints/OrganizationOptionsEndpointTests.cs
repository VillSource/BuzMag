using System.Net;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Json;
using FSH.Framework.Shared.Persistence;
using FSH.Framework.Web.OpenApi;
using FSH.Framework.Web.Versioning;
using Mediator;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NSubstitute;
using Villsource.FSH.Modules.Organization.Contracts.v1.EnumOptions.Queries;
using Villsource.FSH.Modules.Organization.Contracts.v1.LookupOptions.Queries;
using Villsource.ObjectValue;

namespace Villsource.FSH.Modules.Organization.Tests.Endpoints;

public sealed class OrganizationOptionsEndpointTests
{
    private static readonly string[] ExpectedEnumPaths =
    [
        "/api/v1/organizations/enum/cost-center-function-types",
        "/api/v1/organizations/enum/document-types",
        "/api/v1/organizations/enum/job-level-categories"
    ];

    private static readonly string[] ExpectedLookupPaths =
    [
        "/api/v1/organizations/lookup/organization-unit-types",
        "/api/v1/organizations/lookup/job-grades",
        "/api/v1/organizations/lookup/job-families",
        "/api/v1/organizations/lookup/document-types",
        "/api/v1/organizations/lookup/positions",
        "/api/v1/organizations/lookup/jobs",
        "/api/v1/organizations/lookup/cost-centers",
        "/api/v1/organizations/lookup/organization-units",
        "/api/v1/organizations/lookup/legal-entities"
    ];

    [Fact]
    public async Task OpenApi_Should_Expose_Each_Enum_And_Lookup_Endpoint_With_Expected_Tags()
    {
        var sender = Substitute.For<ISender>();
        await using var app = await BuildTestAppAsync(sender);
        using var client = app.GetTestClient();

        var openApiResponse = await client.GetAsync(new Uri("/openapi/v1.json", UriKind.Relative));
        var openApiBody = await openApiResponse.Content.ReadAsStringAsync();
        openApiResponse.StatusCode.ShouldBe(HttpStatusCode.OK, openApiBody);

        using var doc = JsonDocument.Parse(openApiBody);
        var paths = doc.RootElement.GetProperty("paths");

        foreach (string path in ExpectedEnumPaths)
        {
            paths.TryGetProperty(path, out var pathItem).ShouldBeTrue($"Expected OpenAPI path '{path}'");
            var tags = pathItem.GetProperty("get").GetProperty("tags").EnumerateArray().Select(t => t.GetString()).ToList();
            tags.ShouldContain("organization enum option");
        }

        foreach (string path in ExpectedLookupPaths)
        {
            paths.TryGetProperty(path, out var pathItem).ShouldBeTrue($"Expected OpenAPI path '{path}'");
            var tags = pathItem.GetProperty("get").GetProperty("tags").EnumerateArray().Select(t => t.GetString()).ToList();
            tags.ShouldContain("organization lookup option");
        }
    }

    [Fact]
    public async Task Endpoints_Should_Bind_Query_Parameters_And_Dispatch_Expected_Queries()
    {
        var sender = Substitute.For<ISender>();
        IReadOnlyList<UnifiedOptionItemDto> enumItems =
        [
            new UnifiedOptionItemDto("OPERATIONAL", "Operational", null, false, new Dictionary<string, object> { ["sortOrder"] = 1 })
        ];
        sender.Send(Arg.Any<GetJobLevelCategoryEnumOptionsQuery>(), Arg.Any<CancellationToken>())
            .Returns(enumItems);

        var pagedLookup = new PagedResponse<UnifiedOptionItemDto>
        {
            Items =
            [
                new UnifiedOptionItemDto("pos-1", "Tech Lead", null, false, new Dictionary<string, object> { ["code"] = "POS-1" })
            ],
            PageNumber = 2,
            PageSize = 5,
            TotalCount = 6,
            TotalPages = 2
        };
        sender.Send(Arg.Any<GetPositionLookupOptionsQuery>(), Arg.Any<CancellationToken>())
            .Returns(pagedLookup);

        await using var app = await BuildTestAppAsync(sender);
        using var client = app.GetTestClient();

        var enumResponse = await client.GetAsync(new Uri("/api/v1/organizations/enum/job-level-categories?keyword=Oper", UriKind.Relative));
        enumResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        await sender.Received(1).Send(
            Arg.Is<GetJobLevelCategoryEnumOptionsQuery>(q => q.Keyword == "Oper"),
            Arg.Any<CancellationToken>());

        var lookupResponse = await client.GetAsync(
            new Uri("/api/v1/organizations/lookup/positions?orgUnitRefId=ou-123&keyword=Lead&pageNumber=2&pageSize=5", UriKind.Relative));
        lookupResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        await sender.Received(1).Send(
            Arg.Is<GetPositionLookupOptionsQuery>(q =>
                q.OrgUnitRefId == "ou-123" &&
                q.Keyword == "Lead" &&
                q.PageNumber == 2 &&
                q.PageSize == 5),
            Arg.Any<CancellationToken>());
    }

    private static async Task<WebApplication> BuildTestAppAsync(ISender sender)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["OpenApiOptions:Title"] = "Villsource BuzMag API",
            ["OpenApiOptions:Description"] = "Test OpenAPI"
        });

        builder.Services.AddRouting();
        builder.Services.AddAuthentication("Test")
            .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>("Test", _ => { });
        builder.Services.AddAuthorization();
        builder.Services.AddScoped(_ => sender);
        builder.Services.AddScoped(_ => Substitute.For<IMediator>());
        builder.Services.AddHeroVersioning();
        builder.Services.AddHeroOpenApi(builder.Configuration);

        var app = builder.Build();
        app.UseRouting();
        app.UseAuthentication();
        app.UseAuthorization();
        app.UseHeroOpenApi();

        new OrganizationModule().MapEndpoints(app);
        await app.StartAsync();
        return app;
    }

    public sealed class TestAuthHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder)
        : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            var identity = new ClaimsIdentity([new Claim(ClaimTypes.Name, "test-user")], "Test");
            var principal = new ClaimsPrincipal(identity);
            return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(principal, "Test")));
        }
    }
}
