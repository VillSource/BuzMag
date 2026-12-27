using Elsa.Common.Models;
using Elsa.Workflows.Management;
using Elsa.Workflows.Management.Entities;
using Elsa.Workflows.Management.Filters;
using Elsa.Workflows.Runtime;
using Elsa.Workflows.Runtime.Messages;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using FSH.Framework.Core.Context;
using FSH.Framework.Eventing.Abstractions;
using Villsource.BuzMag.Workflows.Data;
using Villsource.BuzMag.Workflows.Contracts.v1.Tasks;
using Villsource.BuzMag.Workflows.Features.v1.Tasks;
using Microsoft.EntityFrameworkCore;
using NSubstitute;
using Shouldly;
using Villsource.BuzMag.Workflows.Contracts.Constants;
using Villsource.BuzMag.Workflows.Contracts.Services;
using Villsource.BuzMag.Workflows.Services;
using Xunit;
using StartWorkflowRequest = Villsource.BuzMag.Workflows.Contracts.Services.StartWorkflowRequest;

namespace Villsource.BuzMag.Workflows.Tests;

public sealed class WorkflowExecutionServiceTests
{
    [Theory]
    [InlineData("", "LV-2026120001", "leave-request", "people", "WorkflowId")]
    [InlineData("wf-leave", "", "leave-request", "people", "CorrelationId")]
    [InlineData("wf-leave", "LV-2026120001", "   ", "people", "ObjectType")]
    [InlineData("wf-leave", "LV-2026120001", "leave-request", "", "SourceName")]
    public async Task StartWorkflowAsync_Should_Fail_When_Required_Param_Missing(
        string workflowId,
        string correlationId,
        string objectType,
        string sourceName,
        string expectedFieldInError)
    {
        var runtime = Substitute.For<IWorkflowRuntime>();
        var store = Substitute.For<IWorkflowDefinitionStore>();
        var user = Substitute.For<ICurrentUser>();
        user.GetUserId().Returns(Guid.NewGuid());
        await using var provider = WorkflowTaskTests.BuildProvider(user, Substitute.For<IEventBus>());
        var db = provider.GetRequiredService<WorkflowsDbContext>();
        var service = new WorkflowExecutionService(
            runtime,
            store,
            NullLogger<WorkflowExecutionService>.Instance, db, user);

        var result = await service.StartWorkflowAsync(
            new StartWorkflowRequest(workflowId, correlationId, objectType, sourceName));

        result.Succeeded.ShouldBeFalse();
        result.WorkflowInstanceId.ShouldBeNull();
        result.ErrorMessage.ShouldNotBeNull();
        result.ErrorMessage.ShouldContain(expectedFieldInError);

        await store.DidNotReceive().FindAsync(Arg.Any<WorkflowDefinitionFilter>(), Arg.Any<CancellationToken>());
        await runtime.DidNotReceive().CreateClientAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task StartWorkflowAsync_Should_Fail_When_Published_Workflow_Not_Found()
    {
        var runtime = Substitute.For<IWorkflowRuntime>();
        var store = Substitute.For<IWorkflowDefinitionStore>();
        store.FindAsync(Arg.Any<WorkflowDefinitionFilter>(), Arg.Any<CancellationToken>())
            .Returns((WorkflowDefinition?)null);

        var user = Substitute.For<ICurrentUser>();
        user.GetUserId().Returns(Guid.NewGuid());
        await using var provider = WorkflowTaskTests.BuildProvider(user, Substitute.For<IEventBus>());
        var db = provider.GetRequiredService<WorkflowsDbContext>();
        var service = new WorkflowExecutionService(
            runtime,
            store,
            NullLogger<WorkflowExecutionService>.Instance, db, user);

        var result = await service.StartWorkflowAsync(
            new StartWorkflowRequest("wf-missing", "LV-2026120001", "leave-request", "people"));

        result.Succeeded.ShouldBeFalse();
        result.ErrorMessage.ShouldNotBeNull();
        result.ErrorMessage.ShouldContain("wf-missing");
        await runtime.DidNotReceive().CreateClientAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task StartWorkflowAsync_Should_Dispatch_Published_Workflow_With_Structured_Inputs_And_Context()
    {
        var client = Substitute.For<IWorkflowClient>();
        client.WorkflowInstanceId.Returns("inst-leave-1");
        CreateAndRunWorkflowInstanceRequest? capturedRequest = null;
        client.CreateAndRunInstanceAsync(
                Arg.Do<CreateAndRunWorkflowInstanceRequest>(r => capturedRequest = r),
                Arg.Any<CancellationToken>())
            .Returns(new RunWorkflowInstanceResponse { WorkflowInstanceId = "inst-leave-1" });

        var runtime = Substitute.For<IWorkflowRuntime>();
        runtime.CreateClientAsync(Arg.Any<CancellationToken>()).Returns(client);

        var store = Substitute.For<IWorkflowDefinitionStore>();
        store.FindAsync(Arg.Any<WorkflowDefinitionFilter>(), Arg.Any<CancellationToken>())
            .Returns(new WorkflowDefinition
            {
                Id = "def-v3",
                DefinitionId = "workflow-a",
                Version = 3,
                IsPublished = true
            });

        var user = Substitute.For<ICurrentUser>();
        user.GetUserId().Returns(Guid.NewGuid());
        await using var provider = WorkflowTaskTests.BuildProvider(user, Substitute.For<IEventBus>());
        var db = provider.GetRequiredService<WorkflowsDbContext>();
        var service = new WorkflowExecutionService(
            runtime,
            store,
            NullLogger<WorkflowExecutionService>.Instance, db, user);

        Guid owner = Guid.NewGuid();
        Guid initiator = Guid.NewGuid();
        var dates = new[] { "2026-12-28", "2026-12-29", "2026-12-30" };
        var context = new Dictionary<string, object?>
        {
            ["ownerUserId"] = owner,
            ["initiatorUserId"] = initiator.ToString(),
            ["documentId"] = "doc-1",
            ["documentNumber"] = "LV-01",
            ["title"] = "Leave request",
            ["leave-day"] = 3,
            ["list"] = dates,
            ["ignored-null"] = null
        };

        var result = await service.StartWorkflowAsync(
            new StartWorkflowRequest(
                WorkflowId: "  workflow-a  ",
                CorrelationId: " LV-2026120001 ",
                ObjectType: " leave-request ",
                SourceName: " people ",
                Context: context));

        result.Succeeded.ShouldBeTrue();
        var document = await db.Tasks.SingleAsync();
        document.InstanceId.ShouldBe("inst-leave-1");
        document.OwnerUserId.ShouldBe(owner);
        document.InitiatorUserId.ShouldBe(initiator);
        document.AssigneeUserId.ShouldBeNull();
        document.DocumentId.ShouldBe("doc-1");
        document.DocumentNumber.ShouldBe("LV-01");
        document.Title.ShouldBe("Leave request");
        var lists = new ListTasksQueryHandler(db, user);
        foreach (Guid viewer in new[] { initiator, owner })
        {
            user.GetUserId().Returns(viewer);
            var item = (await lists.Handle(new ListTasksQuery(false, "Pending"), default)).Items.Single();
            item.TaskId.ShouldBe(document.Id);
            item.AssignmentId.ShouldBeNull();
            item.AssigneeUserId.ShouldBeNull();
            (await lists.Handle(new ListTasksQuery(true), default)).TotalCount.ShouldBe(0);
        }
        user.GetUserId().Returns(initiator);
        var duplicate = await service.StartWorkflowAsync(new StartWorkflowRequest(
            "workflow-a", "LV-2026120001", "leave-request", "people", Context: context));
        duplicate.Succeeded.ShouldBeFalse();
        (await db.Tasks.CountAsync()).ShouldBe(1);
        result.WorkflowInstanceId.ShouldBe("inst-leave-1");
        result.WorkflowDefinitionId.ShouldBe("workflow-a");
        result.WorkflowVersion.ShouldBe(3);
        result.CorrelationId.ShouldBe("LV-2026120001");
        result.ErrorMessage.ShouldBeNull();

        await store.Received(2).FindAsync(
            Arg.Is<WorkflowDefinitionFilter>(f =>
                f.DefinitionId == "workflow-a" &&
                f.VersionOptions.HasValue &&
                f.VersionOptions.Value.IsPublished),
            Arg.Any<CancellationToken>());

        capturedRequest.ShouldNotBeNull();
        capturedRequest.CorrelationId.ShouldBe("LV-2026120001");
        capturedRequest.WorkflowDefinitionHandle.DefinitionId.ShouldBe("workflow-a");
        capturedRequest.WorkflowDefinitionHandle.VersionOptions.ShouldBe(VersionOptions.Published);
        capturedRequest.Input.ShouldNotBeNull();
        capturedRequest.Input[WorkflowInputKeys.SourceName].ShouldBe("people");
        capturedRequest.Input[WorkflowInputKeys.ObjectType].ShouldBe("leave-request");
        capturedRequest.Input[WorkflowInputKeys.CorrelationId].ShouldBe("LV-2026120001");

        var storedContext = capturedRequest.Input[WorkflowInputKeys.Context]
            .ShouldBeOfType<Dictionary<string, object>>();
        storedContext["ownerUserId"].ShouldBe(owner);
        storedContext["documentNumber"].ShouldBe("LV-01");
        storedContext["leave-day"].ShouldBe(3);
        storedContext["list"].ShouldBe(dates);
        storedContext.ShouldNotContainKey("ignored-null");
    }
}
