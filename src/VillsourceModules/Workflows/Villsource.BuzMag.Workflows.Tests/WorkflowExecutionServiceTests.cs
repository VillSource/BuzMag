using Elsa.Common.Models;
using Elsa.Workflows.Management;
using Elsa.Workflows.Management.Entities;
using Elsa.Workflows.Management.Filters;
using Elsa.Workflows.Runtime;
using Elsa.Workflows.Runtime.Messages;
using FSH.Framework.Core.Context;
using FSH.Framework.Eventing.Abstractions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Shouldly;
using StartWorkflowRequest = Villsource.BuzMag.Workflows.Contracts.Services.StartWorkflowRequest;
using Villsource.BuzMag.Workflows.Contracts.Constants;
using Villsource.BuzMag.Workflows.Contracts.Services;
using Villsource.BuzMag.Workflows.Contracts.v1.Tasks;
using Villsource.BuzMag.Workflows.Data;
using Villsource.BuzMag.Workflows.Features.v1.Tasks.Queries;
using Villsource.BuzMag.Workflows.Services;
using Xunit;

namespace Villsource.BuzMag.Workflows.Tests;

public sealed class WorkflowExecutionServiceTests
{
    [Fact]
    public async Task Failed_start_reuses_the_reserved_instance_after_confirming_absence()
    {
        var client = Substitute.For<IWorkflowClient>();
        client.WorkflowInstanceId.Returns("reserved");
        client.CreateAndRunInstanceAsync(Arg.Any<CreateAndRunWorkflowInstanceRequest>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromException<RunWorkflowInstanceResponse>(new InvalidOperationException("Interrupted")),
                Task.FromResult(new RunWorkflowInstanceResponse { WorkflowInstanceId = "reserved" }));
        var runtime = Substitute.For<IWorkflowRuntime>();
        runtime.CreateClientAsync(Arg.Any<CancellationToken>()).Returns(client);
        runtime.CreateClientAsync("reserved", Arg.Any<CancellationToken>()).Returns(client);
        var store = Substitute.For<IWorkflowDefinitionStore>();
        store.FindAsync(Arg.Any<WorkflowDefinitionFilter>(), Arg.Any<CancellationToken>())
            .Returns(new WorkflowDefinition { Id = "v1", DefinitionId = "flow", Version = 1, IsPublished = true });
        var user = Substitute.For<ICurrentUser>();
        user.GetUserId().Returns(Guid.NewGuid());
        await using var provider = WorkflowTaskTests.BuildProvider(user);
        var db = provider.GetRequiredService<WorkflowsDbContext>();
        var service = new WorkflowExecutionService(runtime, store, NullLogger<WorkflowExecutionService>.Instance, db, user);
        var request = new StartWorkflowRequest("flow", "doc", "Request", "Leave");
        await Should.ThrowAsync<InvalidOperationException>(() => service.StartWorkflowAsync(request));
        (await service.StartWorkflowAsync(request)).WorkflowInstanceId.ShouldBe("reserved");
        (await db.WorkflowTasks.SingleAsync()).ExecutionStatus.ShouldBe("Running");
        await runtime.Received(1).CreateClientAsync(Arg.Any<CancellationToken>());
    }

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
        var document = await db.WorkflowTasks.SingleAsync();
        document.InstanceId.ShouldBe("inst-leave-1");
        document.OwnerUserId.ShouldBe(owner);
        document.InitiatorUserId.ShouldBe(initiator);
        document.Assignments.ShouldBeEmpty();
        document.DocumentId.ShouldBe("doc-1");
        document.DocumentNumber.ShouldBe("LV-01");
        document.Title.ShouldBe("Leave request");
        var lists = new ListTasksQueryHandler(db, user);
        foreach (Guid viewer in new[] { initiator, owner })
        {
            user.GetUserId().Returns(viewer);
            var item = (await lists.Handle(new ListTasksQuery(false, "Running"), default)).Items.Single();
            item.TaskRefId.ShouldBe(document.ReferenceId);
            item.AssignmentRefId.ShouldBeNull();
            item.AssigneeUserId.ShouldBeNull();
            (await lists.Handle(new ListTasksQuery(true), default)).TotalCount.ShouldBe(0);
        }
        user.GetUserId().Returns(initiator);
        var duplicate = await service.StartWorkflowAsync(new StartWorkflowRequest(
            "workflow-a", "LV-2026120001", "leave-request", "people", Context: context));
        duplicate.Succeeded.ShouldBeTrue();
        duplicate.WorkflowInstanceId.ShouldBe(result.WorkflowInstanceId);
        (await db.WorkflowTasks.CountAsync()).ShouldBe(1);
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
