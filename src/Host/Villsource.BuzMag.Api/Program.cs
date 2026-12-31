using FSH.Framework.Web;
using FSH.Framework.Web.Modules;
using FSH.Modules.Auditing;
using FSH.Modules.Identity;
using FSH.Modules.Identity.Contracts.v1.Tokens.TokenGeneration;
using FSH.Modules.Identity.Features.v1.Tokens.TokenGeneration;
using FSH.Modules.Multitenancy;
using FSH.Modules.Multitenancy.Contracts.v1.GetTenantStatus;
using FSH.Modules.Webhooks;
using FSH.Modules.Billing;
using FSH.Modules.Catalog;
using FSH.Modules.Tickets;
using FSH.Modules.Multitenancy.Features.v1.GetTenantStatus;
using System.Reflection;
using System.Text.Json.Serialization;
using Villsource.BuzMag.Elsa;
using Microsoft.AspNetCore.HttpOverrides;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

// Serialize enums as string names (reads still accept names or integers). [Flags] enums (AuditTag, BodyCapture)
// opt back to numeric via their own NumericEnumConverter since comma-joined flag strings break bitwise consumers. Frontends mirror this as string unions.
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

if (builder.Environment.IsProduction())
{
    static void Require(IConfiguration config, string key)
    {
        if (string.IsNullOrWhiteSpace(config[key]))
        {
            throw new InvalidOperationException($"Missing required configuration '{key}' in Production.");
        }
    }

    var config = builder.Configuration;
    Require(config, "DatabaseOptions:ConnectionString");
    Require(config, "CachingOptions:Redis");
    Require(config, "JwtOptions:SigningKey");
}

Microsoft.Extensions.DependencyInjection.MediatorDependencyInjectionExtensions.AddMediator(builder.Services, o =>
{
    o.ServiceLifetime = ServiceLifetime.Scoped;
    o.Assemblies = [
        typeof(GenerateTokenCommand),
        typeof(GenerateTokenCommandHandler),
        typeof(GetTenantStatusQuery),
        typeof(GetTenantStatusQueryHandler),
        typeof(FSH.Modules.Auditing.Contracts.AuditEnvelope),
        typeof(FSH.Modules.Auditing.Persistence.AuditDbContext),
        typeof(FSH.Modules.Webhooks.Contracts.v1.CreateWebhookSubscription.CreateWebhookSubscriptionCommand),
        typeof(FSH.Modules.Webhooks.WebhooksModule),
        typeof(FSH.Modules.Billing.Contracts.BillingContractsMarker),
        typeof(FSH.Modules.Billing.BillingModule),
        typeof(FSH.Modules.Catalog.Contracts.CatalogContractsMarker),
        typeof(FSH.Modules.Catalog.CatalogModule),
        typeof(FSH.Modules.Tickets.Contracts.TicketsContractsMarker),
        typeof(FSH.Modules.Tickets.TicketsModule),
        typeof(FSH.Modules.Files.Contracts.v1.Commands.RequestUploadUrlCommand),
        typeof(FSH.Modules.Files.FilesModule),
        typeof(FSH.Modules.Chat.Contracts.v1.Commands.CreateChannelCommand),
        typeof(FSH.Modules.Chat.ChatModule),
        typeof(FSH.Modules.Notifications.Contracts.v1.Commands.MarkNotificationReadCommand),
        typeof(FSH.Modules.Notifications.NotificationsModule),

        typeof(Villsource.BuzMag.MasterData.Contracts.MasterDataContractsMarker),
        typeof(Villsource.BuzMag.MasterData.MasterDataModule),
        typeof(Villsource.BuzMag.Organization.Contracts.OrganizationContractsMarker),
        typeof(Villsource.BuzMag.Organization.OrganizationModule),
        typeof(Villsource.BuzMag.People.Contracts.PeopleContractsMarker),
        typeof(Villsource.BuzMag.People.PeopleModule),
        typeof(Villsource.BuzMag.TimeAttendance.Contracts.TimeAttendanceContractsMarker),
        typeof(Villsource.BuzMag.TimeAttendance.TimeAttendanceModule),
        typeof(Villsource.BuzMag.Leave.Contracts.LeaveContractsMarker),
        typeof(Villsource.BuzMag.Leave.LeaveModule),
        typeof(Villsource.BuzMag.Approval.Contracts.ApprovalContractsMarker),
        typeof(Villsource.BuzMag.Approval.ApprovalModule),
        // typeof(Villsource.FSH.Modules.Employees.Contracts.EmployeesContractsMarker),
        // typeof(Villsource.FSH.Modules.Employees.EmployeesModule),
        // typeof(Villsource.Modules.HumanResource.Contracts.HumanResourceContractsMarker),
        // typeof(Villsource.Modules.HumanResource.HumanResourceModule),
        typeof(Villsource.BuzMag.Elsa.Contracts.ElsaContractsMarker),
        typeof(Villsource.BuzMag.Elsa.ElsaModule),
        typeof(Villsource.BuzMag.Workflows.Contracts.WorkflowsContractsMarker),
        typeof(Villsource.BuzMag.Workflows.WorkflowsModule),
        typeof(Villsource.BuzMag.Oidc.Contracts.OidcContractsMarker),
        typeof(Villsource.BuzMag.Oidc.OidcModule),
        typeof(Villsource.BuzMag.CoreAi.CoreAiModule),
        typeof(Villsource.BuzMag.CoreAi.Contracts.CoreAiContractsMarker),
    ];
});

var moduleAssemblies = new Assembly[]
{
    typeof(IdentityModule).Assembly,
    typeof(MultitenancyModule).Assembly,
    typeof(AuditingModule).Assembly,
    typeof(FSH.Modules.Files.FilesModule).Assembly,
    typeof(WebhooksModule).Assembly,
    typeof(BillingModule).Assembly,
    typeof(CatalogModule).Assembly,
    typeof(TicketsModule).Assembly,
    typeof(FSH.Modules.Chat.ChatModule).Assembly,
    typeof(FSH.Modules.Notifications.NotificationsModule).Assembly,
    
    typeof(Villsource.BuzMag.MasterData.MasterDataModule).Assembly,
    typeof(Villsource.BuzMag.Organization.OrganizationModule).Assembly,
    typeof(Villsource.BuzMag.People.PeopleModule).Assembly,
    typeof(Villsource.BuzMag.TimeAttendance.TimeAttendanceModule).Assembly,
    typeof(Villsource.BuzMag.Leave.LeaveModule).Assembly,
    typeof(Villsource.BuzMag.Approval.ApprovalModule).Assembly,
    // typeof(Villsource.FSH.Modules.Employees.EmployeesModule).Assembly,
    // typeof(Villsource.Modules.HumanResource.HumanResourceModule).Assembly,
    typeof(Villsource.BuzMag.Elsa.ElsaModule).Assembly,
    typeof(Villsource.BuzMag.Workflows.WorkflowsModule).Assembly,
    typeof(Villsource.BuzMag.Oidc.OidcModule).Assembly,
    typeof(Villsource.BuzMag.CoreAi.CoreAiModule).Assembly,
};

builder.AddHeroPlatform(o =>
{
    o.EnableCaching = true;
    o.EnableMailing = true;
    o.EnableJobs = true;
    o.EnableQuotas = true;
    o.EnableSse = true;
    o.EnableRealtime = true;
});

builder.AddModules(moduleAssemblies);

// Self-heal deployments carrying retired per-module `{module}-outbox-dispatcher` Hangfire recurring jobs
// (the outbox is now dispatched by OutboxDispatcherHostedService). No-op once the storage is clean.
builder.Services.AddHostedService<Villsource.BuzMag.Api.OrphanedOutboxRecurringJobCleanupService>();

// Demo data is provisioned by the DbMigrator's `seed-demo` verb, not the API — the API never mutates data on startup.
// See src/Host/Villsource.BuzMag.DbMigrator/README.md.

var app = builder.Build();

app.UseForwardedHeaders();
app.UseHeroPlatform(p =>
{
    p.MapModules = true;
    p.ServeStaticFiles = true;
    p.UseQuotas = true;
    p.MapSseEndpoints = true;
    p.MapRealtime = true;
});

app.MapGet("/", () => Results.Ok(new { message = "hello world!" }))
   .WithTags("PlayGround")
   .AllowAnonymous();
await app.RunAsync();