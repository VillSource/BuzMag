using System.Text.Json;
using FSH.Framework.Web.OpenApi;
using FSH.Framework.Web.Versioning;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Shouldly;
using Xunit;

namespace Villsource.BuzMag.Workflows.Tests;

public sealed class WorkflowOpenApiTests
{
    [Fact]
    public async Task OpenApi_exposes_workflow_operations_for_generated_clients()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Configuration["OpenApiOptions:Title"] = "Workflow API";
        builder.Configuration["OpenApiOptions:Description"] = "Workflow API test";
        builder.Services.AddAuthentication();
        builder.Services.AddAuthorization();
        builder.Services.AddScoped(_ => Substitute.For<ISender>());
        builder.Services.AddHeroVersioning();
        builder.Services.AddHeroOpenApi(builder.Configuration);

        var module = new WorkflowsModule();
        module.ConfigureServices(builder);
        await using var app = builder.Build();
        app.UseHeroOpenApi();
        module.MapEndpoints(app);
        await app.StartAsync();
        using var client = app.GetTestClient();
        var body = await client.GetStringAsync(new Uri("/openapi/v1.json", UriKind.Relative));
        using var document = JsonDocument.Parse(body);
        var paths = document.RootElement.GetProperty("paths");
        var mine = Operation("tasks/my-tasks", "get", "ListMyWorkflowTasks");
        var awaiting = Operation("tasks/awaiting-my-action", "get", "ListWorkflowTasksAwaitingMyAction");
        var list = Operation("user-actions/{instanceId}", "get", "ListWorkflowUserActions");
        var trigger = Operation("user-actions", "post", "TriggerWorkflowUserAction");

        foreach (var operation in new[] { mine, awaiting })
        {
            var size = Parameter(operation, "pageSize");
            size.GetProperty("type").GetString().ShouldBe("integer");
            size.GetProperty("default").GetInt32().ShouldBe(20);
            size.GetProperty("maximum").GetInt32().ShouldBe(100);
            Parameter(operation, "pageNumber").GetProperty("default").GetInt32().ShouldBe(1);
        }
        Parameter(mine, "status").GetProperty("enum").EnumerateArray().Select(s => s.GetString())
            .ShouldBe(new[] { "Starting", "Running", "Completed", "Cancelled", "Failed" });
        list.GetProperty("parameters").EnumerateArray().Single().GetProperty("name").GetString().ShouldBe("instanceId");
        trigger.GetProperty("requestBody").GetProperty("required").GetBoolean().ShouldBeTrue();

        var schemas = document.RootElement.GetProperty("components").GetProperty("schemas");
        var request = schemas.GetProperty("TriggerUserActionRequest");
        request.GetProperty("required").EnumerateArray().Select(s => s.GetString()).Order()
            .ShouldBe(new[] { "action", "instanceId" });
        request.GetProperty("properties").TryGetProperty("taskId", out _).ShouldBeFalse();
        var page = schemas.GetProperty("PagedResponseOfWorkflowTaskDto");
        page.GetProperty("required").EnumerateArray().Select(s => s.GetString()).ShouldContain("items");
        page.GetProperty("properties").GetProperty("totalCount").GetProperty("type").GetString().ShouldBe("integer");
        var fields = schemas.GetProperty("WorkflowTaskDto").GetProperty("properties");
        foreach (string name in new[] { "assignmentRefId", "assigneeUserId", "activityExecutionId", "message", "businessStatus", "assignmentStatus" })
            fields.GetProperty(name).GetProperty("type").EnumerateArray().Select(t => t.GetString()).ShouldContain("null");
        fields.TryGetProperty("taskId", out _).ShouldBeFalse();
        fields.TryGetProperty("assignmentId", out _).ShouldBeFalse();
        fields.TryGetProperty("taskRefId", out _).ShouldBeTrue();
        fields.GetProperty("executionStatus")
            .GetProperty("enum").GetArrayLength().ShouldBe(5);

        JsonElement Operation(string path, string method, string id)
        {
            var operation = paths.GetProperty("/api/v1/workflows/" + path).GetProperty(method);
            operation.GetProperty("operationId").GetString().ShouldBe(id);
            operation.GetProperty("tags")[0].GetString().ShouldBe("Workflows");
            operation.GetProperty("summary").GetString().ShouldNotBeNullOrWhiteSpace();
            operation.GetProperty("description").GetString().ShouldNotBeNullOrWhiteSpace();
            var responses = operation.GetProperty("responses");
            responses.GetProperty("200").GetProperty("content").GetProperty("application/json")
                .TryGetProperty("schema", out _).ShouldBeTrue();
            foreach (string code in new[] { "400", "401", "403" })
                responses.GetProperty(code).GetProperty("content").TryGetProperty("application/problem+json", out _).ShouldBeTrue();
            return operation;
        }

        static JsonElement Parameter(JsonElement operation, string name) =>
            operation.GetProperty("parameters").EnumerateArray().Single(p => p.GetProperty("name").GetString() == name)
                .GetProperty("schema");
    }
}
